using System.Windows.Threading;
using Vitrine.Coeur;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Spotlight;
using Forms = System.Windows.Forms;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Spotlight : une barre de recherche (Alt+Espace) sur Everything et les applis du menu Démarrer.
/// Allumé, il ne tient qu'un raccourci ; la barre est créée à la première ouverture puis cachée.
/// Rien ne tourne entre deux ouvertures.
/// </summary>
public sealed class WidgetSpotlight : IWidget
{
    /// <summary>Le catalogue des applis est relu à l'ouverture s'il a plus que cet âge.</summary>
    private static readonly TimeSpan AgeMaxApplis = TimeSpan.FromMinutes(2);

    private ContexteWidget? _contexte;
    private OptionsSpotlight _options = new();
    private Recents _recents = new();
    private MoteurRecherche? _moteur;
    private SourceApplis? _applis;
    private FenetreSpotlight? _fenetre;
    private Voile? _voile;
    private string _filtre = MoteurRecherche.Tout;
    private DateTime _applisLues = DateTime.MinValue;
    private bool _eteint;

    public string Id => "spotlight";
    public string Nom => "Spotlight";
    public bool AllumeParDefaut => true;

    public void Allumer(ContexteWidget contexte)
    {
        _contexte = contexte;
        _eteint = false;
        _options = contexte.Lire<OptionsSpotlight>();
        _recents = new Recents(_options.Recents);

        var lanceur = new LanceurWindows();
        _applis = new SourceApplis(new CatalogueAppsFolder(), lanceur);
        _moteur = new MoteurRecherche([_applis, new SourceEverything(new EverythingSdk(), lanceur, () => DateTime.Now)], contexte.Journaliser);
        RafraichirApplis();

        Raccourci raccourci;
        try
        {
            raccourci = Raccourci.Lire(_options.Raccourci);
        }
        catch (FormatException e)
        {
            contexte.Journaliser($"{e.Message} : Alt+Espace à la place");
            raccourci = Raccourci.Lire("Alt+Espace");
        }
        contexte.Raccourci(raccourci, Basculer);
        contexte.AlExtinction(() => _eteint = true);
    }

    public void Eteindre()
    {
        _fenetre?.Close();
        _voile?.Close();
        _fenetre = null;
        _voile = null;
        _moteur = null;
        _applis = null;
        _contexte = null;
    }

    private void Basculer()
    {
        if (_fenetre is { IsVisible: true }) Cacher();
        else Ouvrir();
    }

    private void Ouvrir()
    {
        if (_moteur is null) return;
        if (_fenetre is null) CreerFenetre();
        if (DateTime.Now - _applisLues > AgeMaxApplis) RafraichirApplis();

        var ecran = Forms.Screen.FromPoint(Forms.Cursor.Position).Bounds;
        _filtre = MoteurRecherche.Tout;
        _voile?.Close();
        _voile = new Voile();
        _voile.Couvrir(ecran);
        _fenetre!.Montrer(ecran);
        Afficher(null);
    }

    private void CreerFenetre()
    {
        _fenetre = new FenetreSpotlight();
        _fenetre.TexteChange += texte => _ = Chercher(texte);
        _fenetre.FiltreChange += sens =>
        {
            var filtres = _moteur!.Filtres;
            var i = (filtres.ToList().IndexOf(_filtre) + sens + filtres.Count) % filtres.Count;
            _filtre = filtres[i];
            _ = Chercher(_texte);
        };
        _fenetre.Choisi += Executer;
        _fenetre.Fermee += Cacher;
    }

    private string _texte = "";

    private async Task Chercher(string texte)
    {
        _texte = texte;
        if (_moteur is not { } moteur) return;
        if (texte.Trim().Length == 0)
        {
            Afficher(null);
            _ = moteur.Chercher("", _filtre); // abandonne une recherche encore en cours
            return;
        }
        var reponse = await moteur.Chercher(texte, _filtre);
        if (reponse is null || _eteint || _fenetre is null) return;
        Afficher(reponse);
    }

    /// <summary>Une réponse du moteur, ou les récents (null : rien de tapé).</summary>
    private void Afficher(Reponse? reponse)
    {
        if (_fenetre is null || _moteur is null) return;
        _fenetre.AfficherFiltres(_moteur.Filtres, _filtre);
        if (reponse is null)
        {
            _fenetre.AfficherPanne(null);
            var recents = _recents.AAfficher(DateTime.Now);
            _fenetre.AfficherResultats(recents.Count > 0 ? [new GroupeResultats(Recents.Groupe, recents)] : [], "", null);
            return;
        }
        var panne = reponse.Pannes.FirstOrDefault();
        _fenetre.AfficherPanne(panne?.Message, panne?.Remede?.Libelle, panne?.Remede is { } remede ? () => Remedier(remede) : null);
        _fenetre.AfficherResultats(reponse.Groupes, reponse.Texte, panne is null ? $"Rien pour « {reponse.Texte} »" : null,
            applisSeules: panne?.Source == "everything");
    }

    private void Remedier(ActionResultat remede)
    {
        try
        {
            remede.Executer();
        }
        catch (Exception e)
        {
            _contexte?.Journaliser($"{remede.Libelle} : {e.Message}");
            _fenetre?.AfficherPanne($"{remede.Libelle} : échec ({e.Message})");
            return;
        }
        _fenetre?.AfficherPanne("Everything démarre…");
        // Le client met un instant à répondre : la recherche est relancée une fois, un peu plus tard.
        var minuterie = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        minuterie.Tick += (_, _) =>
        {
            minuterie.Stop();
            if (_fenetre is { IsVisible: true }) _ = Chercher(_texte);
        };
        minuterie.Start();
    }

    private void Executer(Resultat resultat, Geste geste)
    {
        if (_moteur is null) return;
        var action = _moteur.Actions(resultat).FirstOrDefault(a => a.Geste == geste);
        if (action is null) return;
        try
        {
            action.Executer();
        }
        catch (Exception e)
        {
            _contexte?.Journaliser($"{action.Libelle} {resultat.Cle} : {e.Message}");
            _fenetre?.AfficherPanne($"Impossible d'ouvrir « {resultat.Titre} » : {e.Message}");
            return;
        }
        if (geste != Geste.CtrlC)
        {
            _recents.Noter(resultat, DateTime.Now);
            _options.Recents = _recents.Liste.ToList();
            _contexte?.Enregistrer(_options);
        }
        Cacher();
    }

    private void Cacher()
    {
        _fenetre?.Hide();
        _voile?.Close();
        _voile = null;
    }

    private void RafraichirApplis()
    {
        var applis = _applis;
        var contexte = _contexte;
        if (applis is null || contexte is null) return;
        _applisLues = DateTime.Now;
        Task.Run(() =>
        {
            try
            {
                applis.Rafraichir();
            }
            catch (Exception e)
            {
                contexte.Journaliser($"lecture des applis : {e.GetBaseException().Message}");
            }
        });
    }
}
