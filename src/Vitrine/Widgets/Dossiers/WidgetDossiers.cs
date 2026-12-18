using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Vitrine.Coeur.Dossiers;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Placement;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// Les dossiers du bureau (docs/bureau.md) : une pastille de l'étagère. Allumés, ils rangent les
/// icônes du Bureau (source Bureau : les fichiers ne bougent pas) dans des chemises posées sur le
/// bureau, et les icônes de Windows sont masquées (<see cref="GardeIcones"/>). Éteints (pastille),
/// les icônes reviennent. Une icône nouvelle sur le Bureau arrive dans « Arrivées ».
/// </summary>
public sealed class WidgetDossiers : IWidget, IPastille
{
    /// <summary>Un dossier, au trait (24 × 24).</summary>
    private const string Trace = "M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z";
    private const string IconeNouveau = "M12 8v8M8 12h8M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z";

    private ContexteWidget? _contexte;
    private EtatDossiers _etat = new();
    private Rangement _rangement = new(new EtatDossiers());
    private SourceBureau? _source;
    private readonly List<VueDossier> _vues = [];
    private PanneauReglages? _panneau;
    private DispatcherTimer? _attenteEcrans;

    public string Id => "dossiers";
    public string Nom => "Dossiers";
    public string? Icone => Trace;

    /// <summary>Au lancement, les dossiers passent avant tout le reste (démarrage rapide).</summary>
    public bool AfficheEnPremier => true;

    internal CacheIcones Icones { get; private set; } = new(32);

    private static App Appli => (App)System.Windows.Application.Current;

    public void Allumer(ContexteWidget contexte)
    {
        _contexte = contexte;
        _etat = contexte.Lire<EtatDossiers>();
        _rangement = new Rangement(_etat);
        var presents = SourceBureau.Lire();
        _rangement.Accorder(presents);
        DonnerDesPlaces();
        Enregistrer();

        var echelle = Ecrans.Lire().Select(e => e.Echelle).DefaultIfEmpty(1).Max();
        Icones = new CacheIcones((int)Math.Ceiling(32 * echelle));
        _source = contexte.Garder(new SourceBureau(System.Windows.Application.Current.Dispatcher));
        _source.Change += Resynchroniser;
        _source.Renomme += Renommer;
        _source.CorbeilleChange += RelireCorbeille;
        SystemEvents.DisplaySettingsChanged += EcransChanges;
        FondFlou.Change += Reflouter;
        contexte.AlExtinction(() =>
        {
            SystemEvents.DisplaySettingsChanged -= EcransChanges;
            FondFlou.Change -= Reflouter;
            _attenteEcrans?.Stop();
            _panneau?.Fermer();
            foreach (var v in _vues) v.Dispose();
            _vues.Clear();
        });

        Rebatir();
        _ = Afficher(contexte, presents);
    }

    /// <summary>
    /// Les icônes d'abord (2 s au plus), puis les dossiers en fondu, puis seulement le masquage des
    /// icônes de Windows : le bureau ne reste jamais sans rien.
    /// </summary>
    private async Task Afficher(ContexteWidget contexte, IReadOnlyList<string> presents)
    {
        try
        {
            var chrono = Stopwatch.StartNew();
            var chargement = Icones.Charger(presents);
            await Task.WhenAny(chargement, Task.Delay(2000));
            if (contexte.Libere) return;
            Placer();
            foreach (var v in _vues)
            {
                v.Appliquer();
                v.Paraitre(fondu: true);
            }
            Appli.Icones.Masquer();
            contexte.Journaliser($"{_rangement.Dossiers.Count} dossiers, {presents.Count} icônes");
            await chargement;
            contexte.Journaliser($"icônes lues en {chrono.ElapsedMilliseconds} ms");
            if (contexte.Libere) return;
            foreach (var v in _vues) v.Appliquer();
        }
        catch (Exception e)
        {
            Appli.Services.Journal.Erreur(Id, "affichage", e);
        }
    }

    public void Eteindre()
    {
        // Pastille éteinte : les icônes de Windows reviennent. En quittant, l'app s'en charge (ou
        // non, pour une mise à jour qui relance aussitôt).
        if (!Appli.Quitte) Appli.Icones.Remettre();
        _contexte = null;
    }

    internal void Enregistrer() => _contexte?.Enregistrer(_etat);

    // --- Vues ---

    /// <summary>Une vue par dossier, dans l'ordre ; celles des dossiers supprimés s'en vont.</summary>
    private void Rebatir()
    {
        foreach (var v in _vues.Where(v => !_rangement.Dossiers.Contains(v.Dossier)).ToList())
        {
            v.Dispose();
            _vues.Remove(v);
        }
        foreach (var d in _rangement.Dossiers.Where(d => _vues.All(v => v.Dossier != d)))
            _vues.Add(new VueDossier(this, d));
    }

    private void Placer()
    {
        var ecrans = Ecrans.Lire();
        foreach (var v in _vues) v.Placer(CadreDe(v.Dossier, ecrans));
    }

    private static Cadre CadreDe(Dossier d, IReadOnlyList<Ecran> ecrans) =>
        Disposition.Recaler(d.Place, Chemise.Largeur, Chemise.Hauteur, ecrans);

    /// <summary>
    /// Un dossier sans place prend la première case libre de la grille d'office, sur
    /// <paramref name="ecran"/> (celui du dossier d'où on l'a créé) ou sur le principal.
    /// </summary>
    private void DonnerDesPlaces(Ecran? ecran = null)
    {
        var ecrans = Ecrans.Lire();
        if (ecrans.Count == 0) return;
        foreach (var d in _rangement.Dossiers.Where(d => d.Place is null))
        {
            var pris = _rangement.Dossiers.Where(a => a.Place is not null).Select(a => CadreDe(a, ecrans)).ToList();
            for (var rang = 0; rang < 200; rang++)
            {
                var place = Disposition.PlaceEnGrille(rang);
                if (ecran is not null)
                {
                    place.Ecran = ecran.Nom;
                    place.ZoneEcran = ecran.Zone;
                }
                var cadre = Disposition.Recaler(place, Chemise.Largeur, Chemise.Hauteur, ecrans);
                if (pris.Any(p => p.Recouvrement(cadre) > 0)) continue;
                d.Place = Disposition.Ancrer(cadre, ecrans);
                break;
            }
        }
    }

    /// <summary>Le fond d'écran a changé : le flou sous chaque chemise est à refaire.</summary>
    private void Reflouter()
    {
        foreach (var v in _vues) v.Reflouter();
    }

    internal void Recaler(VueDossier vue) => vue.Placer(CadreDe(vue.Dossier, Ecrans.Lire()));

    /// <summary>Un dossier vient d'être lâché : il retient sa place, sur son écran.</summary>
    internal void Poser(VueDossier vue, Cadre cadre)
    {
        vue.Dossier.Place = Disposition.Ancrer(cadre, Ecrans.Lire());
        Enregistrer();
    }

    /// <summary>Une seule liste déroulée à la fois.</summary>
    internal void FermerLesAutres(VueDossier vue)
    {
        foreach (var v in _vues.Where(v => v != vue)) v.Replier();
    }

    private void Actualiser()
    {
        Rebatir();
        foreach (var v in _vues) v.Appliquer();
    }

    // --- Le Bureau change ---

    private async void Resynchroniser()
    {
        var presents = SourceBureau.Lire();
        if (!_rangement.Accorder(presents)) return;
        Enregistrer();
        Actualiser();
        await Icones.Charger(presents);
        if (_contexte is not null) Actualiser();
    }

    private async void Renommer(string ancien, string nouveau)
    {
        if (!_rangement.Renomme(ancien, nouveau)) return;
        Icones.Oublier(ancien);
        Enregistrer();
        await Icones.Charger([nouveau]);
        if (_contexte is not null) Actualiser();
    }

    private async void RelireCorbeille()
    {
        Icones.Oublier(SourceBureau.Corbeille);
        await Icones.Charger([SourceBureau.Corbeille]);
        if (_contexte is not null) Actualiser();
    }

    private void EcransChanges(object? sender, EventArgs e)
    {
        var dispatcher = System.Windows.Application.Current.Dispatcher;
        dispatcher.BeginInvoke(() =>
        {
            if (_attenteEcrans is null)
            {
                _attenteEcrans = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(500) };
                _attenteEcrans.Tick += (_, _) =>
                {
                    _attenteEcrans.Stop();
                    if (_contexte is not null) Placer();
                };
            }
            _attenteEcrans.Stop();
            _attenteEcrans.Start();
        });
    }

    // --- Actions ---

    internal void Ouvrir(string chemin)
    {
        try
        {
            // Une icône système (« ::{CLSID} ») s'ouvre dans l'Explorateur, comme shell:::{CLSID}.
            var demande = IconesSysteme.Est(chemin)
                ? new ProcessStartInfo("explorer.exe", "shell:" + chemin)
                : new ProcessStartInfo(chemin) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(chemin) ?? "" };
            Process.Start(demande)?.Dispose();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Appli.Services.Journal.Erreur(Id, $"ouverture de {Path.GetFileName(chemin)}", e);
        }
    }

    /// <summary>Clic droit sur une icône : menu de Windows, puis « Retirer du dossier » et « Ranger dans ».</summary>
    internal void MenuElement(VueDossier vue, string chemin)
    {
        var lignes = new List<MenuShell.Ligne>();
        if (vue.Dossier.Id != Rangement.IdArrivees)
            lignes.Add(new("Retirer du dossier", () => Deplacer(chemin, Rangement.IdArrivees)));
        var autres = _rangement.Dossiers.Where(d => d != vue.Dossier)
            .Select(d => new MenuShell.Ligne(d.Nom, () => Deplacer(chemin, d.Id))).ToList();
        lignes.Add(new("Ranger dans", null, autres));
        MenuShell.Ouvrir(chemin, lignes);
    }

    private void Deplacer(string chemin, string idDossier)
    {
        _rangement.Deplacer(chemin, idDossier);
        Enregistrer();
        Actualiser();
    }

    /// <summary>Clic droit sur une chemise : réglages du dossier, nouveau dossier.</summary>
    internal void MenuChemise(VueDossier vue, UIElement cible) =>
        MenuWidget.OuvrirLignes(cible,
        [
            (MenuWidget.IconeReglages, "Réglages du dossier", () => OuvrirReglages(vue)),
            (IconeNouveau, "Nouveau dossier", () => NouveauDossier(vue)),
        ]);

    private void OuvrirReglages(VueDossier vue)
    {
        _panneau?.Fermer();
        var editeur = new EditeurDossier(vue.Dossier, Enregistrer);
        editeur.Change += r =>
        {
            vue.Appliquer();
            if (ReferenceEquals(r, Plaque.Flou)) vue.Reflouter();
        };
        var supprimer = vue.Dossier.Id == Rangement.IdArrivees
            ? ((string, Action)?)null
            : ("Supprimer le dossier", () => Supprimer(vue.Dossier.Id));
        var panneau = new PanneauReglages(editeur, supprimer);
        panneau.Closed += (_, _) =>
        {
            if (_panneau == panneau) _panneau = null;
        };
        _panneau = panneau;
        panneau.Montrer(vue.CadreChemise);
    }

    private void NouveauDossier(VueDossier origine)
    {
        var ecran = Disposition.EcranDe(origine.CadreChemise, Ecrans.Lire());
        var dossier = _rangement.Creer("Nouveau dossier");
        // Chaque nouveau dossier prend la couleur suivante du nuancier.
        var nuancier = ReglagesDossier.Couleur.Nuancier;
        new EditeurDossier(dossier, () => { }).Changer(ReglagesDossier.Couleur, nuancier[(_rangement.Dossiers.Count - 1) % nuancier.Count]);
        DonnerDesPlaces(ecran);
        Enregistrer();
        Actualiser();
        var vue = _vues.First(v => v.Dossier == dossier);
        Recaler(vue);
        vue.Paraitre(fondu: true);
        OuvrirReglages(vue);
    }

    private void Supprimer(string id)
    {
        _rangement.Supprimer(id);
        Enregistrer();
        Actualiser();
    }
}
