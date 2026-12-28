using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Vitrine.Coeur.Dossiers;
using Vitrine.Coeur.Placement;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// Un dossier à l'écran : sa chemise (une fenêtre sans focus posée sur le bureau, déplaçable au
/// glisser, aimantée à la grille de 15 px, Maj sans aimant), sa liste déroulée, et le déroulé
/// (<see cref="Deroulement"/>) mené par une minuterie d'un coup, armée seulement quand une
/// échéance est prévue.
/// </summary>
internal sealed class VueDossier : IDisposable
{
    /// <summary>Marge transparente autour de la chemise, pour les icônes qui se lèvent.</summary>
    private const double Marge = 14;
    private const double Seuil = 4;

    private readonly WidgetDossiers _module;
    private readonly FenetreSansFocus _fenetre;
    private readonly Chemise _chemise = new();
    private readonly Deroulement _deroule;
    private readonly DispatcherTimer _minuterie;
    private FeuilleDossier? _feuille;
    private (double X, double Y)? _appui;
    private Cadre _depart;
    private bool _glisse;
    private bool _enMenu;

    public VueDossier(WidgetDossiers module, Dossier dossier)
    {
        _module = module;
        Dossier = dossier;
        _deroule = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(1));
        _deroule.Change += Changer;
        _minuterie = new DispatcherTimer(DispatcherPriority.Normal);
        _minuterie.Tick += (_, _) =>
        {
            _minuterie.Stop();
            _deroule.Avancer(DateTime.Now);
            Planifier();
        };

        _chemise.Margin = new Thickness(Marge);
        _fenetre = new FenetreSansFocus
        {
            Title = dossier.Nom,
            Width = Chemise.Largeur + 2 * Marge,
            Height = Chemise.Hauteur + 2 * Marge,
            UseLayoutRounding = true,
            FontFamily = Verre.Police,
            Foreground = Verre.Texte,
            Content = _chemise,
            Opacity = 0,
        };
        _fenetre.SourceInitialized += (_, _) =>
        {
            HwndSource.FromHwnd(Hwnd)?.AddHook(Recevoir);
            TenueAuFond.Suivre(_fenetre, Hwnd, () => _fenetre.IsVisible && !_glisse);
        };
        _chemise.MouseEnter += (_, _) => Entrer();
        _chemise.MouseLeave += (_, _) => Sortir();
        _chemise.MouseLeftButtonDown += Appuyer;
        _chemise.MouseMove += Bouger;
        _chemise.MouseLeftButtonUp += (_, _) => Lacher();
        _chemise.LostMouseCapture += (_, _) => Lacher();
        _chemise.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            _deroule.Fermer();
            _module.MenuChemise(this, _chemise);
        };
        Appliquer();
    }

    public Dossier Dossier { get; }

    private nint Hwnd => new WindowInteropHelper(_fenetre).EnsureHandle();

    /// <summary>Le cadre de la chemise à l'écran, en pixels physiques (sans la marge).</summary>
    public Cadre CadreChemise
    {
        get
        {
            var r = Natif.CadreFenetre(Hwnd);
            var e = r.Largeur / (Chemise.Largeur + 2 * Marge);
            return new Cadre(r.X + Marge * e, r.Y + Marge * e, Chemise.Largeur * e, Chemise.Hauteur * e);
        }
    }

    private EditeurDossier Editeur => new(Dossier, () => { });

    /// <summary>Relit le dossier (nom, icônes, réglages) et redessine la chemise et sa liste.</summary>
    public void Appliquer()
    {
        var editeur = Editeur;
        _deroule.Ouverture = ReglagesDossier.OuvertureDe(editeur.Valeur(ReglagesDossier.Ouvrir));
        _deroule.Delai = ReglagesDossier.DureeDelai(editeur.Valeur(ReglagesDossier.Delai));
        _fenetre.Title = Dossier.Nom;
        _chemise.Remplir(Dossier.Nom, Dossier.Elements.Count,
            Dossier.Elements.Take(3).Select(_module.Icones.Icone).ToList(), Couleur, Apparence.De(editeur).Opacite);
        if (_feuille is not null) RemplirFeuille(_feuille);
    }

    private Color Couleur => (Color)ColorConverter.ConvertFromString(Editeur.Valeur(ReglagesDossier.Couleur));

    /// <summary>Place la chemise à ce cadre (pixels physiques, sans la marge), rattachée au bureau, au fond.</summary>
    public void Placer(Cadre chemise, bool reflouter = true)
    {
        var e = chemise.Largeur / Chemise.Largeur;
        var cadre = new Cadre(chemise.X - Marge * e, chemise.Y - Marge * e, (Chemise.Largeur + 2 * Marge) * e, (Chemise.Hauteur + 2 * Marge) * e);
        var hwnd = Hwnd;
        Natif.Placer(hwnd, cadre, avecTaille: false);
        if (!_fenetre.IsVisible) _fenetre.Show();
        Natif.Placer(hwnd, cadre, avecTaille: false);
        Natif.SurLeBureau(hwnd);
        Natif.AuFond(hwnd);
        if (reflouter) Reflouter();
    }

    /// <summary>
    /// Recalcule le fond d'écran flouté derrière la chemise, à sa place du moment, selon le réglage
    /// « Flou » de la plaque (0 : le fond net, sans image).
    /// </summary>
    public void Reflouter()
    {
        var flou = Apparence.De(Editeur).Flou;
        _chemise.Fond(flou > 0 ? FondFlou.Rendre(CadreChemise, flou) : null);
    }

    /// <summary>Fait paraître la chemise en fondu (au lancement, quand tout est prêt).</summary>
    public void Paraitre(bool fondu) =>
        _fenetre.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(fondu ? 350 : 0)));

    // --- Déroulé ---

    public void Entrer()
    {
        if (_glisse) return;
        _deroule.Entrer(DateTime.Now);
        Planifier();
        Survol();
    }

    public void Sortir()
    {
        if (_enMenu || _glisse) return;
        // Passée de la chemise à la liste (ou l'inverse) : la souris est encore sur le dossier.
        if (_chemise.IsMouseOver || _feuille?.IsMouseOver == true) return;
        _deroule.Sortir(DateTime.Now);
        Planifier();
        Survol();
    }

    private void Planifier()
    {
        _minuterie.Stop();
        if (_deroule.Echeance is not { } echeance) return;
        var reste = echeance - DateTime.Now;
        _minuterie.Interval = reste > TimeSpan.Zero ? reste : TimeSpan.FromMilliseconds(1);
        _minuterie.Start();
    }

    private void Survol() => _chemise.Survoler(_deroule.Survole || _deroule.Etat != EtatDeroulement.Ferme);

    private void Changer()
    {
        switch (_deroule.Etat)
        {
            case EtatDeroulement.Attente:
                _chemise.Attendre(_deroule.Delai);
                break;
            case EtatDeroulement.Ouvert:
                _chemise.Remplie();
                OuvrirFeuille();
                break;
            default:
                _chemise.Videe();
                FermerFeuille();
                break;
        }
        Survol();
    }

    private void OuvrirFeuille()
    {
        if (_feuille is not null) return;
        _module.FermerLesAutres(this);
        _feuille = new FeuilleDossier(this);
        RemplirFeuille(_feuille);
        var cadre = CadreChemise;
        _feuille.Montrer(cadre, Disposition.EcranDe(cadre, Ecrans.Lire()), Apparence.De(Editeur));
    }

    private void RemplirFeuille(FeuilleDossier feuille) =>
        feuille.Remplir(Dossier.Elements.Select(c => (c, _module.Icones.Nom(c), _module.Icones.Icone(c))).ToList(),
            Editeur.Valeur(ReglagesDossier.Vue) == "icones", Couleur);

    private void FermerFeuille()
    {
        _feuille?.Close();
        _feuille = null;
    }

    /// <summary>Replie la liste (une autre s'ouvre, une icône vient d'être ouverte…).</summary>
    public void Replier()
    {
        _deroule.Fermer();
        Planifier();
    }

    public void OuvrirElement(string chemin)
    {
        Replier();
        _module.Ouvrir(chemin);
    }

    public void MenuElement(string chemin)
    {
        _enMenu = true;
        _minuterie.Stop();
        try
        {
            _module.MenuElement(this, chemin);
        }
        finally
        {
            _enMenu = false;
            Sortir();
        }
    }

    // --- Déplacer le dossier ---

    private void Appuyer(object sender, MouseButtonEventArgs e)
    {
        _appui = Natif.Curseur();
        _depart = CadreChemise;
        _chemise.CaptureMouse();
        e.Handled = true;
    }

    private void Bouger(object sender, MouseEventArgs e)
    {
        if (_appui is not { } appui) return;
        var (x, y) = Natif.Curseur();
        if (!_glisse)
        {
            if (Math.Abs(x - appui.X) < Seuil && Math.Abs(y - appui.Y) < Seuil) return;
            _glisse = true;
            _deroule.Fermer();
            Planifier();
            _chemise.Survoler(false);
            _chemise.Fond(null); // refait au lâcher : trop coûteux à chaque pas
        }
        var ecran = Disposition.EcranDe(new Cadre(x, y, 1, 1), Ecrans.Lire());
        var f = ecran.Echelle;
        // La prise garde sa place dans la chemise, même en changeant d'échelle d'écran.
        var priseX = (appui.X - _depart.X) / _depart.Largeur;
        var priseY = (appui.Y - _depart.Y) / _depart.Hauteur;
        var l = Chemise.Largeur * f;
        var h = Chemise.Hauteur * f;
        Placer(Disposition.Grille(new Cadre(x - priseX * l, y - priseY * h, l, h), ecran, actif: !Natif.MajEnfoncee), reflouter: false);
    }

    private void Lacher()
    {
        if (_appui is null) return;
        var glisse = _glisse;
        _appui = null;
        _glisse = false;
        if (_chemise.IsMouseCaptured) _chemise.ReleaseMouseCapture();
        if (glisse)
        {
            _module.Poser(this, CadreChemise);
            Reflouter();
            return;
        }
        _deroule.Cliquer();
        Planifier();
    }

    private nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        // Échelle changée ou Explorateur relancé (lien au bureau perdu) : on remet le dossier à sa place.
        if ((message == Natif.WM_DPICHANGED || message == Natif.WM_TASKBARCREATED) && !_glisse)
            _fenetre.Dispatcher.BeginInvoke(() => _module.Recaler(this));
        return 0;
    }

    public void Dispose()
    {
        _minuterie.Stop();
        _deroule.Change -= Changer;
        FermerFeuille();
        _fenetre.Close();
    }
}
