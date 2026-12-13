using System.Windows.Threading;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Spotlight;
using Forms = System.Windows.Forms;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// La barre de recherche, commune aux deux widgets Spotlight : la pastille (Alt+Espace) et la barre
/// posée sur le bureau. Elle existe tant qu'un des deux est allumé et disparaît avec le dernier ;
/// sa fenêtre n'est créée qu'à la première ouverture, puis cachée. Rien ne tourne entre deux
/// ouvertures. Les récents sont lus chez le premier widget allumé et enregistrés chez chacun.
/// </summary>
internal sealed class BarreSpotlight
{
    /// <summary>Le catalogue des applis est relu à l'ouverture s'il a plus que cet âge.</summary>
    private static readonly TimeSpan AgeMaxApplis = TimeSpan.FromMinutes(2);

    private static BarreSpotlight? _commune;

    private readonly List<ContexteWidget> _proprietaires = [];
    private readonly Recents _recents;
    private MoteurRecherche? _moteur;
    private SourceApplis? _applis;
    private FenetreSpotlight? _fenetre;
    private Voile? _voile;
    private string _filtre = MoteurRecherche.Tout;
    private DateTime _applisLues = DateTime.MinValue;
    private bool _eteint;

    private BarreSpotlight(ContexteWidget premier)
    {
        _recents = new Recents(premier.Lire<OptionsSpotlight>().Recents);
        _proprietaires.Add(premier);
        var lanceur = new LanceurWindows();
        _applis = new SourceApplis(new CatalogueAppsFolder(), lanceur);
        _moteur = new MoteurRecherche([_applis, new SourceEverything(new EverythingSdk(), lanceur, () => DateTime.Now)], Journaliser);
        RafraichirApplis();
    }

    /// <summary>
    /// La barre commune, créée au besoin, pour un widget qui s'allume. Le jeton rendu est confié
    /// au contexte : à l'extinction du dernier widget, la barre est fermée et tout est libéré.
    /// </summary>
    public static (BarreSpotlight Barre, IDisposable Jeton) Prendre(ContexteWidget contexte)
    {
        if (_commune is null) _commune = new BarreSpotlight(contexte);
        else _commune._proprietaires.Add(contexte);
        var barre = _commune;
        return (barre, new Rendre(() => barre.Lacher(contexte)));
    }

    private void Lacher(ContexteWidget contexte)
    {
        _proprietaires.Remove(contexte);
        if (_proprietaires.Count > 0) return;
        _eteint = true;
        _fenetre?.Close();
        _voile?.Close();
        _fenetre = null;
        _voile = null;
        _moteur = null;
        _applis = null;
        if (_commune == this) _commune = null;
    }

    private void Journaliser(string texte)
    {
        if (_proprietaires.FirstOrDefault() is { } c) c.Journaliser(texte);
    }

    /// <summary>Ouvre ou ferme la barre ; ouverte, elle prend la taille réglée chez <paramref name="depuis"/>.</summary>
    public void Basculer(ContexteWidget depuis)
    {
        if (_fenetre is { IsVisible: true }) Cacher();
        else Ouvrir(depuis);
    }

    /// <summary>Ouvre la barre à la taille réglée chez le widget d'où on l'ouvre (lue à chaque ouverture).</summary>
    public void Ouvrir(ContexteWidget depuis)
    {
        if (_moteur is null) return;
        if (_fenetre is null) CreerFenetre();
        if (DateTime.Now - _applisLues > AgeMaxApplis) RafraichirApplis();

        var ecran = Forms.Screen.FromPoint(Forms.Cursor.Position).Bounds;
        _filtre = MoteurRecherche.Tout;
        _voile?.Close();
        _voile = new Voile();
        _voile.Couvrir(ecran);
        var taille = ReglagesSpotlight.TailleDe(depuis.Valeur(ReglagesSpotlight.Taille));
        _fenetre!.Montrer(ecran, TaillesBarre.Facteur(taille));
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
            Journaliser($"{remede.Libelle} : {e.Message}");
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
            Journaliser($"{action.Libelle} {resultat.Cle} : {e.Message}");
            _fenetre?.AfficherPanne($"Impossible d'ouvrir « {resultat.Titre} » : {e.Message}");
            return;
        }
        if (geste != Geste.CtrlC)
        {
            _recents.Noter(resultat, DateTime.Now);
            var liste = _recents.Liste.ToList();
            foreach (var c in _proprietaires)
            {
                var options = c.Lire<OptionsSpotlight>();
                options.Recents = liste;
                c.Enregistrer(options);
            }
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
        if (applis is null) return;
        _applisLues = DateTime.Now;
        Task.Run(() =>
        {
            try
            {
                applis.Rafraichir();
            }
            catch (Exception e)
            {
                Journaliser($"lecture des applis : {e.GetBaseException().Message}");
            }
        });
    }

    private sealed class Rendre(Action action) : IDisposable
    {
        private Action? _action = action;

        public void Dispose()
        {
            _action?.Invoke();
            _action = null;
        }
    }
}
