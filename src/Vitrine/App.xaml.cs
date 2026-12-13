using System.Windows;
using System.Windows.Threading;
using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>
/// Le socle : un seul processus, pas de fenêtre d'app. Il prend le verrou d'instance, charge les
/// réglages, trouve les widgets (<see cref="DecouverteWidgets"/>) et rallume ceux laissés allumés,
/// puis vit dans la zone de notification. Le reste se fait sur événement.
/// </summary>
public partial class App : System.Windows.Application
{
    private VerrouInstance? _verrou;
    private Journal _journal = null!;
    private MagasinReglages _magasin = null!;
    private Raccourcis _raccourcis = null!;
    private IconeNotification _icone = null!;
    private DemarrageWindows? _demarrage;

    internal Lancement Lancement { get; private set; } = null!;
    internal GestionnaireWidgets Widgets { get; private set; } = null!;
    internal ServicesSocle Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            Lancement = Lancement.Lire(e.Args);
        }
        catch (ArgumentException erreur)
        {
            MessageBox.Show($"{erreur.Message}.\nLance Vitrine sans argument.", "Vitrine",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown();
            return;
        }

        var chemins = Chemins.DansAppData(Lancement.NomDossier);
        _journal = new Journal(chemins.Journal);
        _verrou = VerrouInstance.Prendre(Lancement.NomVerrou, AttenteVerrou);
        if (_verrou is null)
        {
            _journal.Ecrire("socle", "déjà lancée, cette copie s'arrête");
            Shutdown();
            return;
        }
        DispatcherUnhandledException += Planter;
        _journal.Ecrire("socle", $"lancée ({Lancement.NomDossier}, {Environment.ProcessPath})");

        _magasin = new MagasinReglages(chemins.Reglages, _journal);
        _magasin.Charger();
        _raccourcis = new Raccourcis();
        Services = new ServicesSocle(_journal, _raccourcis, Dispatcher);
        // Les widgets posés ont en plus les réglages de leur plaque de verre, appliqués par le socle.
        Widgets = new GestionnaireWidgets(DecouverteWidgets.Trouver(typeof(App).Assembly), _magasin, Services,
            w => w is WidgetPose ? Plaque.Reglages : []);

        // Une copie d'essai (--instance) ne s'inscrit jamais au démarrage de Windows.
        if (!Lancement.EstEssai && Environment.ProcessPath is { } exe)
        {
            _demarrage = new DemarrageWindows(new CleDemarrageRegistre(), exe);
            AppliquerDemarrage();
        }

        _icone = new IconeNotification(this, Lancement.EstEssai ? $"Vitrine ({Lancement.Instance})" : "Vitrine");
        DemarrerEtagere();
        Widgets.Demarrer();
        DemarrerMiseAJour();
    }

    internal bool DemarrageDisponible => _demarrage is not null;
    internal bool DemarrerAvecWindows => _magasin.Actuels.DemarrerAvecWindows;

    internal void ChoisirDemarrage(bool voulu)
    {
        _magasin.Actuels.DemarrerAvecWindows = voulu;
        _magasin.Enregistrer();
        AppliquerDemarrage();
    }

    private void AppliquerDemarrage()
    {
        try
        {
            _demarrage?.Appliquer(_magasin.Actuels.DemarrerAvecWindows);
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            _journal.Erreur("socle", "démarrage avec Windows", e);
        }
    }

    private void Planter(object sender, DispatcherUnhandledExceptionEventArgs e) =>
        _journal.Erreur("socle", "erreur non rattrapée", e.Exception);

    internal void Quitter()
    {
        ArreterMiseAJour();
        Widgets.ToutEteindre();
        _icone.Dispose();
        _raccourcis.Dispose();
        _journal.Ecrire("socle", "fermée");
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _verrou?.Dispose();
        base.OnExit(e);
    }
}
