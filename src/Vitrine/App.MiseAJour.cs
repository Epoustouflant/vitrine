using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Windows.Threading;
using Vitrine.Coeur;
using Forms = System.Windows.Forms;

namespace Vitrine;

// Zone de la mise à jour (fil 4) : ce fichier lui appartient.
/// <summary>
/// Mise à jour depuis les publications GitHub du dépôt, reprise de Témoin : vérifiée une minute après
/// le lancement puis chaque jour, et à la demande depuis le menu de l'icône, qui propose ensuite
/// l'installation. Rien ne s'installe seul. Une copie d'essai (--instance) ne vérifie qu'à la demande.
/// </summary>
public partial class App
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(5) };
    private readonly CancellationTokenSource _arretMiseAJour = new();
    private readonly SuiviMiseAJour _suiviMiseAJour =
        new(MiseAJour.SurTroisChiffres(Assembly.GetEntryAssembly()?.GetName().Version));
    private DispatcherTimer? _minuterieMiseAJour;
    private Forms.ToolStripMenuItem? _itemMiseAJour;

    private static string? CheminExe => Environment.ProcessPath;

    /// <summary>Attente du verrou quand Vitrine vient d'être relancée par sa mise à jour.</summary>
    private TimeSpan AttenteVerrou => Lancement.ApresMiseAJour ? TimeSpan.FromSeconds(15) : TimeSpan.Zero;

    /// <summary>Ligne du menu de l'icône : rechercher, ou installer la version trouvée.</summary>
    internal Forms.ToolStripMenuItem CreerItemMiseAJour()
    {
        _itemMiseAJour = new Forms.ToolStripMenuItem();
        _itemMiseAJour.Click += async (_, _) =>
        {
            if (_suiviMiseAJour.Disponible is not null) await Installer();
            else await Rechercher(manuelle: true);
        };
        AfficherMiseAJour();
        return _itemMiseAJour;
    }

    /// <summary>Au lancement, après l'icône.</summary>
    private void DemarrerMiseAJour()
    {
        if (CheminExe is { } exe) MiseAJour.Nettoyer(exe);
        if (Lancement.ApresMiseAJour) _journal.Ecrire("mise à jour", $"relancée en {_suiviMiseAJour.Actuelle}");
        if (Lancement.EstEssai) return;
        _minuterieMiseAJour = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
        _minuterieMiseAJour.Tick += async (_, _) =>
        {
            _minuterieMiseAJour.Interval = TimeSpan.FromDays(1);
            await Rechercher(manuelle: false);
        };
        _minuterieMiseAJour.Start();
    }

    private void ArreterMiseAJour()
    {
        _minuterieMiseAJour?.Stop();
        _arretMiseAJour.Cancel();
    }

    private void AfficherMiseAJour()
    {
        if (_itemMiseAJour is null) return;
        var menu = _suiviMiseAJour.Menu;
        _itemMiseAJour.Text = menu.Texte;
        _itemMiseAJour.Enabled = menu.Actif;
    }

    private async Task Rechercher(bool manuelle)
    {
        if (!_suiviMiseAJour.CommencerRecherche()) return;
        AfficherMiseAJour();
        var resultat = await new SourceMiseAJour(Http).Verifier(_suiviMiseAJour.Actuelle, _arretMiseAJour.Token);
        if (_arretMiseAJour.IsCancellationRequested) return;
        if (resultat.Erreur is { } erreur) _journal.Ecrire("mise à jour", $"vérification : {erreur}");
        var bulle = _suiviMiseAJour.FinirRecherche(resultat, manuelle);
        AfficherMiseAJour();
        if (bulle is not null) _icone?.Bulle(bulle);
    }

    private async Task Installer()
    {
        if (CheminExe is not { } exe || _suiviMiseAJour.CommencerInstallation() is not { } version) return;
        AfficherMiseAJour();
        var nouveau = exe + ".nouveau";
        var erreur = await new SourceMiseAJour(Http).Telecharger(version, nouveau, _arretMiseAJour.Token);
        if (_arretMiseAJour.IsCancellationRequested) return;
        if (erreur is null)
        {
            try
            {
                MiseAJour.Remplacer(exe, nouveau);
                var relance = new ProcessStartInfo(exe) { UseShellExecute = false };
                foreach (var argument in Lancement.ArgumentsRelance) relance.ArgumentList.Add(argument);
                Process.Start(relance);
                _journal.Ecrire("mise à jour", $"{version.Version} installée, relance");
                Quitter(remettreIcones: false);
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
            {
                _journal.Erreur("mise à jour", "remplacement de l'exe", e);
                erreur = $"Impossible de remplacer {MiseAJour.NomExe} : relance Vitrine puis réessaie";
            }
        }
        else
        {
            _journal.Ecrire("mise à jour", $"téléchargement : {erreur}");
        }
        var bulle = _suiviMiseAJour.EchecInstallation(erreur);
        AfficherMiseAJour();
        _icone?.Bulle(bulle);
    }
}
