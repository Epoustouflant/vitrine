using Microsoft.Win32;
using System.Windows.Threading;
using Vitrine.Coeur;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>
/// L'étagère et le placement. Fermée, il ne reste que les widgets posés et un abonnement aux
/// changements d'écrans : rien ne tourne. Ouverte (Ctrl+Alt+V ou l'icône), un voile couvre chaque
/// écran et l'étagère de verre monte au bas de l'écran de la souris ; on en tire un widget pour le
/// poser (il s'allume), on l'y remet pour le ranger (il s'éteint). Échap ou clic dans le vide la
/// referme. Les calculs (aimant, ancrage, recalage) sont dans <see cref="Disposition"/>.
/// </summary>
internal sealed class Etagere : IDisposable
{
    private static readonly Raccourci Echap = new(Modificateurs.Aucun, 0x1B);

    private readonly GestionnaireWidgets _widgets;
    private readonly Placements _placements;
    private readonly Journal _journal;
    private readonly Raccourcis _raccourcis;
    private readonly bool _essai;
    private readonly List<FenetreVoile> _voiles = [];
    private readonly Dictionary<string, FenetreGuides> _guides = [];
    private FenetreEtagere? _fenetre;
    private IDisposable? _echap;
    private Glisse? _glisse;
    private DispatcherTimer? _attenteEcrans;
    private PanneauReglages? _panneau;

    private readonly EditeurReglages _reglagesEtagere;

    public Etagere(GestionnaireWidgets widgets, Placements placements, MagasinReglages magasin, Journal journal,
        Raccourcis raccourcis, bool essai)
    {
        _reglagesEtagere = EditeurReglages.Etagere(magasin);
        _reglagesEtagere.Change += _ => _fenetre?.Habiller(Vitrine.Apparence.De(_reglagesEtagere));
        _widgets = widgets;
        _placements = placements;
        _journal = journal;
        _raccourcis = raccourcis;
        _essai = essai;
        _widgets.Change += Changer;
        _widgets.ReglageChange += ReglageChange;
        SystemEvents.DisplaySettingsChanged += EcransChanges;
        FondFlou.Change += Reflouter;
    }

    /// <summary>Le fond d'écran a changé : les plaques floutées sont à refaire.</summary>
    private void Reflouter()
    {
        foreach (var w in Poses) w.Fenetre?.Reflouter();
    }

    public bool Ouverte => _fenetre is not null;

    /// <summary>Les widgets montrés sur l'étagère, dans l'ordre du gestionnaire.</summary>
    public IEnumerable<IWidget> Montres =>
        _widgets.Widgets.Where(w => _essai || w is not WidgetPose { EssaiSeulement: true });

    public bool EstAllume(IWidget widget) => _widgets.EstAllume(widget.Id);

    private IEnumerable<WidgetPose> Poses =>
        _widgets.Widgets.OfType<WidgetPose>().Where(w => _widgets.EstAllume(w.Id) && w.Fenetre is not null);

    public void Basculer()
    {
        if (Ouverte) Fermer();
        else Ouvrir();
    }

    public void Ouvrir()
    {
        if (Ouverte) return;
        var ecrans = Ecrans.Lire();
        foreach (var ecran in ecrans)
        {
            var voile = new FenetreVoile(ecran, Fermer);
            voile.Montrer();
            _voiles.Add(voile);
        }
        // Voile, puis widgets posés, puis étagère : tous devant, même un jeu plein écran, et
        // chacun au-dessus du précédent, pour glisser ou ranger les widgets.
        foreach (var w in Poses) w.Fenetre!.ToujoursDevant = true;
        _fenetre = new FenetreEtagere(this, Ecrans.SousCurseur(ecrans));
        _fenetre.Montrer(Vitrine.Apparence.De(_reglagesEtagere));
        _echap = _raccourcis.Inscrire(Echap, AppuiEchap);
        _journal.Ecrire("étagère", "ouverte");
    }

    public void Fermer()
    {
        if (!Ouverte) return;
        if (_glisse is not null) FinGlisser(annuler: true);
        _echap?.Dispose();
        _echap = null;
        _fenetre?.Close();
        _fenetre = null;
        foreach (var voile in _voiles) voile.Close();
        _voiles.Clear();
        foreach (var w in Poses) Ranger(w.Fenetre!);
        _journal.Ecrire("étagère", "fermée");
    }

    private void AppuiEchap()
    {
        // Échap est pris par l'étagère (raccourci global) : il ferme d'abord le panneau de réglages.
        if (_panneau is not null) _panneau.Fermer();
        else if (_glisse is not null) FinGlisser(annuler: true);
        else Fermer();
    }

    /// <summary>Clic sur une pastille : allume ou éteint le widget.</summary>
    public void BasculerPastille(IWidget widget)
    {
        if (_widgets.EstAllume(widget.Id)) _widgets.Eteindre(widget.Id);
        else if (!_widgets.Allumer(widget.Id)) _fenetre?.Signaler(widget, "Ne démarre pas : voir le journal.");
    }

    // --- Widgets posés ---

    private void Changer(IWidget widget)
    {
        if (widget is WidgetPose { Fenetre: { } fenetre } pose && _widgets.EstAllume(pose.Id))
        {
            fenetre.Etagere = this;
            Montrer(pose);
        }
        _fenetre?.Remplir();
    }

    /// <summary>Place la fenêtre du widget d'après sa place retenue, et la montre.</summary>
    private void Montrer(WidgetPose widget)
    {
        if (widget.Fenetre is not { } fenetre) return;
        var placement = _placements.De(widget.Id);
        fenetre.ChoisirTaille(placement.Taille);
        fenetre.Habiller(Apparence(widget));
        var cadre = _placements.CadreDe(widget.Id, widget.Taille.Width, widget.Taille.Height, Ecrans.Lire());
        Natif.Placer(fenetre.Hwnd, cadre, avecTaille: false);
        if (!fenetre.IsVisible) fenetre.Show();
        Natif.Placer(fenetre.Hwnd, cadre, avecTaille: false);
        if (Ouverte) fenetre.ToujoursDevant = true;
        else Ranger(fenetre);
    }

    /// <summary>
    /// Rang du widget hors placement : toujours devant, ou au fond sur le papier peint ; dans les
    /// deux cas rattaché au bureau, pour rester visible après Win+D.
    /// </summary>
    private void Ranger(FenetreWidget fenetre)
    {
        if (!Natif.SurLeBureau(fenetre.Hwnd)) _journal.Ecrire("étagère", "bureau introuvable : Win+D masquera les widgets");
        var devant = _placements.De(fenetre.Widget.Id).ToujoursDevant;
        fenetre.ToujoursDevant = devant;
        if (!devant) Natif.AuFond(fenetre.Hwnd);
    }

    /// <summary>Remet le widget à sa place retenue (échelle ou écrans changés).</summary>
    public void Recaler(WidgetPose widget)
    {
        if (_glisse is null && _widgets.EstAllume(widget.Id)) Montrer(widget);
    }

    private void EcransChanges(object? sender, EventArgs e)
    {
        // Windows envoie plusieurs avis à la suite (branchement, échelle, barre des tâches) : on
        // attend qu'il se calme, puis on recale une fois.
        if (_attenteEcrans is null)
        {
            _attenteEcrans = new DispatcherTimer(DispatcherPriority.Background, System.Windows.Application.Current.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(500),
            };
            _attenteEcrans.Tick += (_, _) =>
            {
                _attenteEcrans!.Stop();
                _journal.Ecrire("étagère", "écrans changés, widgets recalés");
                Fermer();
                foreach (var w in Poses.ToList()) Montrer(w);
            };
        }
        System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
        {
            _attenteEcrans.Stop();
            _attenteEcrans.Start();
        });
    }

    // --- Menu ---

    public void OuvrirMenu(FenetreWidget fenetre)
    {
        var id = fenetre.Widget.Id;
        MenuWidget.Ouvrir(fenetre, _placements.De(id),
            taille =>
            {
                _placements.ChoisirTaille(id, taille);
                Montrer(fenetre.Widget);
            },
            devant =>
            {
                _placements.ChoisirDevant(id, devant);
                if (!Ouverte) Ranger(fenetre);
            },
            AReglages(fenetre.Widget) ? () => OuvrirReglages(id) : null,
            () => _widgets.Eteindre(id));
    }

    // --- Réglages ---

    /// <summary>
    /// Ouvre le panneau de réglages d'un widget : à côté de lui s'il est posé, sinon près de la
    /// souris. Un seul panneau à la fois. Rien pour un widget sans réglage déclaré.
    /// </summary>
    public bool AReglages(IWidget widget) => _widgets.ReglagesDe(widget.Id).Count > 0;

    /// <summary>La plaque du widget selon ses réglages communs.</summary>
    public Apparence Apparence(WidgetPose widget) => Vitrine.Apparence.De(_widgets, widget.Id);

    /// <summary>Un réglage de plaque a changé : on rhabille le widget posé et sa miniature.</summary>
    private void ReglageChange(string id, Reglage reglage)
    {
        if (!Plaque.Reglages.Contains(reglage)) return;
        if (_widgets.Widgets.FirstOrDefault(w => w.Id == id) is WidgetPose { Fenetre: { } fenetre } pose)
            fenetre.Habiller(Apparence(pose));
        _fenetre?.Remplir();
    }

    public void OuvrirReglages(string id)
    {
        var widget = _widgets.Widgets.FirstOrDefault(w => w.Id == id);
        if (widget is null || !AReglages(widget)) return;
        var pres = widget is WidgetPose { Fenetre: { IsVisible: true } fenetre } ? fenetre.Cadre : (Cadre?)null;
        OuvrirPanneau(_widgets.EditeurDe(widget.Id), pres);
        _journal.Ecrire("étagère", $"réglages de {id} ouverts");
    }

    /// <summary>Les réglages de l'étagère elle-même (sa plaque), à côté d'elle.</summary>
    public void OuvrirReglagesEtagere()
    {
        if (_fenetre is null) return;
        OuvrirPanneau(_reglagesEtagere, _fenetre.CadreVerre);
        _journal.Ecrire("étagère", "réglages de l'étagère ouverts");
    }

    private void OuvrirPanneau(IEditeurReglages reglages, Cadre? pres)
    {
        _panneau?.Fermer();
        var panneau = new PanneauReglages(reglages);
        panneau.Closed += (_, _) =>
        {
            if (_panneau == panneau) _panneau = null;
        };
        _panneau = panneau;
        panneau.Montrer(pres);
    }

    // --- Glisser ---

    private sealed class Glisse(WidgetPose widget, FenetreWidget fenetre, bool apercu, double priseX, double priseY,
        IReadOnlyList<Ecran> ecrans, List<Cadre> voisins)
    {
        public WidgetPose Widget => widget;
        public FenetreWidget Fenetre => fenetre;
        public bool Apercu => apercu;
        public double PriseX => priseX;
        public double PriseY => priseY;
        public IReadOnlyList<Ecran> Ecrans => ecrans;
        public List<Cadre> Voisins => voisins;

        /// <summary>Dernier cadre retenu ; null si le widget est au-dessus de l'étagère (à ranger).</summary>
        public Cadre? Dernier { get; set; }
    }

    /// <summary>On tire la miniature d'un widget éteint : un aperçu suit la souris.</summary>
    public void DebutGlisserDepuisEtagere(WidgetPose widget, double priseX, double priseY)
    {
        var apercu = new FenetreWidget(widget, widget.CreerApercu());
        apercu.ChoisirTaille(_placements.De(widget.Id).Taille);
        apercu.Habiller(Apparence(widget));
        apercu.ToujoursDevant = true;
        DebutGlisser(widget, apercu, apercu: true, priseX, priseY);
        apercu.Show();
        Glisser();
    }

    /// <summary>Début d'un glisser ; la prise est la place du curseur dans le widget (0 à 1).</summary>
    public void DebutGlisser(WidgetPose widget, FenetreWidget fenetre, bool apercu, double priseX, double priseY)
    {
        var voisins = Poses.Where(w => w != widget).Select(w => w.Fenetre!.Cadre).ToList();
        _glisse = new Glisse(widget, fenetre, apercu, priseX, priseY, Ecrans.Lire(), voisins);
        fenetre.ToujoursDevant = true;
    }

    public void Glisser()
    {
        if (_glisse is not { } g) return;
        var (x, y) = Natif.Curseur();
        var ecran = Disposition.EcranDe(new Cadre(x, y, 1, 1), g.Ecrans);
        var f = PlacementWidget.Facteur(_placements.De(g.Widget.Id).Taille) * ecran.Echelle;
        var l = g.Widget.Taille.Width * f;
        var h = g.Widget.Taille.Height * f;
        var propose = new Cadre(x - g.PriseX * l, y - g.PriseY * h, l, h);

        if (_fenetre is not null && _fenetre.Cadre.Contient(x, y))
        {
            // Au-dessus de l'étagère : lâché ici, il y retourne.
            g.Dernier = null;
            g.Fenetre.Opacity = 0.5;
            CacherGuides();
            Natif.Placer(g.Fenetre.Hwnd, propose, avecTaille: false);
            return;
        }
        var aimantage = Disposition.Aimanter(propose, ecran, g.Voisins, actif: !Natif.MajEnfoncee);
        g.Dernier = aimantage.Cadre;
        g.Fenetre.Opacity = 1;
        Natif.Placer(g.Fenetre.Hwnd, aimantage.Cadre, avecTaille: false);
        MontrerGuides(ecran, aimantage);
    }

    public void FinGlisser(bool annuler)
    {
        if (_glisse is not { } g) return;
        _glisse = null;
        CacherGuides();
        var id = g.Widget.Id;
        if (g.Apercu) g.Fenetre.Close();
        else g.Fenetre.Opacity = 1;

        if (annuler)
        {
            if (!g.Apercu) Montrer(g.Widget);
        }
        else if (g.Dernier is not { } cadre)
        {
            if (!g.Apercu)
            {
                _widgets.Eteindre(id);
                _journal.Ecrire("étagère", $"{id} rangé");
            }
        }
        else
        {
            _placements.Poser(id, cadre, g.Ecrans);
            if (!g.Apercu) Montrer(g.Widget);
            else if (!_widgets.Allumer(id)) _fenetre?.Signaler(g.Widget, "Ne démarre pas : voir le journal.");
        }
    }

    private void MontrerGuides(Ecran ecran, Aimantage aimantage)
    {
        foreach (var (nom, autre) in _guides)
            if (nom != ecran.Nom) autre.Effacer();
        if (!_guides.TryGetValue(ecran.Nom, out var guides))
            _guides[ecran.Nom] = guides = new FenetreGuides(ecran);
        guides.Dessiner(aimantage);
    }

    private void CacherGuides()
    {
        foreach (var guides in _guides.Values) guides.Close();
        _guides.Clear();
    }

    public void Dispose()
    {
        _panneau?.Fermer();
        Fermer();
        _attenteEcrans?.Stop();
        SystemEvents.DisplaySettingsChanged -= EcransChanges;
        FondFlou.Change -= Reflouter;
        _widgets.Change -= Changer;
        _widgets.ReglageChange -= ReglageChange;
    }
}
