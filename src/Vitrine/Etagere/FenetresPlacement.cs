using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Documents;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>Le voile d'un écran pendant que l'étagère est ouverte : un clic dans le vide la referme.</summary>
internal sealed class FenetreVoile : FenetreSansFocus
{
    private readonly Ecran _ecran;

    public FenetreVoile(Ecran ecran, Action fermer)
    {
        _ecran = ecran;
        Title = "Vitrine : voile";
        Background = Verre.Voile;
        ToujoursDevant = true;
        MouseLeftButtonDown += (_, _) => fermer();
        MouseRightButtonDown += (_, _) => fermer();
    }

    public void Montrer()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        Natif.Placer(hwnd, _ecran.Travail, avecTaille: true);
        Show();
        Natif.Placer(hwnd, _ecran.Travail, avecTaille: true);
    }
}

/// <summary>
/// Les guides de l'aimant sur un écran pendant le glisser (maquette « glisser ») : trait blanc
/// le long du bord aimanté, cote de la marge. Les clics la traversent.
/// </summary>
internal sealed class FenetreGuides : FenetreSansFocus
{
    private readonly Ecran _ecran;
    private readonly Canvas _toile = new();
    private bool _placee;

    public FenetreGuides(Ecran ecran)
    {
        _ecran = ecran;
        Title = "Vitrine : guides";
        Traversante = true;
        ToujoursDevant = true;
        Content = _toile;
        _toile.Effect = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 0, Opacity = 0.7, Color = Colors.Black };
    }

    public void Effacer() => _toile.Children.Clear();

    public void Dessiner(Aimantage aimantage)
    {
        if (!_placee)
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
            Natif.Placer(hwnd, _ecran.Travail, avecTaille: true);
            Show();
            Natif.Placer(hwnd, _ecran.Travail, avecTaille: true);
            _placee = true;
        }
        _toile.Children.Clear();
        // Repères : les axes du milieu de l'écran, discrets, tant qu'on glisse ici.
        var t = _ecran.Travail;
        foreach (var axe in new[] { new Trait(t.CentreX, t.Y, t.CentreX, t.Bas), new Trait(t.X, t.CentreY, t.Droite, t.CentreY) })
            if (!aimantage.Guides.Contains(axe)) _toile.Children.Add(Repere(axe));
        foreach (var guide in aimantage.Guides) _toile.Children.Add(Ligne(guide));
        foreach (var cote in aimantage.Cotes)
        {
            _toile.Children.Add(Ligne(cote.Trait));
            var (x, y) = Local((cote.Trait.X1 + cote.Trait.X2) / 2, (cote.Trait.Y1 + cote.Trait.Y2) / 2);
            var horizontale = cote.Trait.Y1 == cote.Trait.Y2;
            var texte = new TextBlock
            {
                Text = cote.Valeur.ToString("0"),
                FontFamily = Verre.Police,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
            };
            Canvas.SetLeft(texte, horizontale ? x - 6 : x + 6);
            Canvas.SetTop(texte, horizontale ? y - 18 : y - 7);
            _toile.Children.Add(texte);
        }
    }

    private Line Repere(Trait t)
    {
        var ligne = Ligne(t);
        ligne.StrokeThickness = 1;
        ligne.StrokeDashArray = [6, 6];
        ligne.Opacity = 0.35;
        return ligne;
    }

    private Line Ligne(Trait t)
    {
        var (x1, y1) = Local(t.X1, t.Y1);
        var (x2, y2) = Local(t.X2, t.Y2);
        return new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.White, StrokeThickness = 2 };
    }

    // Pixels physiques du bureau → pixels logiques de cette fenêtre, posée sur la zone de travail.
    private (double X, double Y) Local(double x, double y) =>
        ((x - _ecran.Travail.X) / _ecran.Echelle, (y - _ecran.Travail.Y) / _ecran.Echelle);
}

/// <summary>
/// L'étagère de verre (maquette « etagere ») : une case par widget, au bas de l'écran de la souris.
/// Widget à poser : sa miniature, à tirer sur le bureau (estompée s'il est déjà posé). Widget sans
/// place (Spotlight) : une pastille, allumée ou non d'un clic.
/// </summary>
internal sealed class FenetreEtagere : FenetreSansFocus
{
    private const double Miniature = 0.56;
    private const double OmbreWpf = 30; // marge laissée autour du verre pour son ombre, sans flou

    private readonly Border _verre;
    private double Ombre => _verre.Margin.Left;
    private const double Seuil = 4;

    private readonly Etagere _etagere;
    private readonly Ecran _ecran;
    private readonly StackPanel _cases = new() { Orientation = Orientation.Horizontal };
    private readonly TextBlock _message = new()
    {
        FontSize = 12,
        Foreground = Verre.Doux,
        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
        Margin = new Thickness(0, 8, 0, 0),
        Visibility = Visibility.Collapsed,
    };

    public FenetreEtagere(Etagere etagere, Ecran ecran)
    {
        _etagere = etagere;
        _ecran = ecran;
        Title = "Vitrine : étagère";
        SizeToContent = SizeToContent.WidthAndHeight;
        ToujoursDevant = true;
        UseLayoutRounding = true;
        FontFamily = Verre.Police;
        Foreground = Verre.Texte;
        Content = _verre = new Border
        {
            Margin = new Thickness(OmbreWpf),
            Padding = new Thickness(26, 16, 26, 12),
            CornerRadius = new CornerRadius(Verre.Rayon),
            Background = Verre.Etagere,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            Effect = Verre.Ombre(),
            Child = new StackPanel { Children = { _cases, _message } },
        };
        // Clic droit sur le verre, hors des cases : les réglages de l'étagère (sa plaque).
        _verre.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            _etagere.OuvrirReglagesEtagere();
        };
        SizeChanged += (_, _) =>
        {
            Positionner();
            Rhabiller();
        };
        Remplir();
    }

    private nint Hwnd => new System.Windows.Interop.WindowInteropHelper(this).Handle;

    public Cadre Cadre => Natif.CadreFenetre(Hwnd);

    /// <summary>Le verre seul, sans la marge de l'ombre (pixels physiques).</summary>
    public Cadre CadreVerre
    {
        get
        {
            var c = Cadre;
            var m = Ombre * _ecran.Echelle;
            return new Cadre(c.X + m, c.Y + m, c.Largeur - 2 * m, c.Hauteur - 2 * m);
        }
    }

    /// <summary>
    /// Montre l'étagère, invisible le temps de capturer ce qui est derrière elle (voile et
    /// fenêtres) pour la flouter, puis habillée de sa plaque (<see cref="Habiller"/>).
    /// </summary>
    public void Montrer(Apparence apparence)
    {
        _apparence = apparence;
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        Opacity = 0;
        // Posée d'abord sur son écran, pour en prendre l'échelle avant d'être mesurée.
        Natif.Placer(hwnd, new Cadre(_ecran.Travail.X, _ecran.Travail.Y, 1, 1), avecTaille: false);
        Show();
        Positionner();
        // Après le rendu du voile et des fenêtres de l'étagère : la capture les voit à l'écran.
        Dispatcher.BeginInvoke(() =>
        {
            _montree = true;
            Rhabiller();
            Opacity = 1;
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private Apparence? _apparence;
    private bool _montree;
    private (Cadre Zone, BitmapSource Image)? _capture;

    /// <summary>La plaque de l'étagère a changé (panneau de réglages).</summary>
    public void Habiller(Apparence apparence)
    {
        _apparence = apparence;
        Rhabiller();
    }

    /// <summary>
    /// Applique la plaque : ce qui est derrière l'étagère, capturé une fois à l'ouverture (et à
    /// chaque changement de taille), flouté du rayon choisi, sous la teinte. Sans capture possible :
    /// la teinte seule, assez couvrante (<see cref="Apparence.SansFlou"/>).
    /// </summary>
    private void Rhabiller()
    {
        if (_apparence is not { } apparence || !_montree) return;
        ImageSource? fond = null;
        if (apparence.Flou > 0)
        {
            var zone = CadreVerre;
            if (_capture is not { } c || c.Zone != zone)
                _capture = Capturer(zone) is { } image ? (zone, image) : null;
            if (_capture is { } capture) fond = FondFlou.Flouter(capture.Image, MargeCapture, apparence.Flou);
        }
        (fond is null ? apparence.SansFlou() : apparence).Appliquer(_verre, 1, fond);
    }

    /// <summary>
    /// Ce qui est derrière le verre : l'étagère, en place, est exclue des captures le temps de la
    /// sienne, puis y revient. Null si Windows refuse l'un ou l'autre.
    /// </summary>
    private BitmapSource? Capturer(Cadre zone)
    {
        if (!NatifVerre.ExclureDeLaCapture(Hwnd)) return null;
        try
        {
            return FondFlou.Capturer(zone, MargeCapture);
        }
        finally
        {
            NatifVerre.ExclureDeLaCapture(Hwnd, exclure: false);
        }
    }

    /// <summary>Marge capturée autour du verre : le flou le plus fort permis.</summary>
    private static readonly int MargeCapture = (int)Coeur.Modules.Plaque.Flou.Max;

    /// <summary>Centrée au bas de la zone de travail, à 24 px au-dessus de la barre des tâches.</summary>
    private void Positionner()
    {
        if (!IsVisible) return;
        var e = _ecran.Echelle;
        var l = ActualWidth * e;
        var h = ActualHeight * e;
        var t = _ecran.Travail;
        var cadre = new Cadre(t.CentreX - l / 2, t.Bas - (Disposition.Marge - Ombre) * e - h, l, h);
        Natif.Placer(new System.Windows.Interop.WindowInteropHelper(this).Handle, cadre, avecTaille: false);
    }

    public void Signaler(Coeur.Modules.IWidget widget, string texte)
    {
        _message.Text = $"{widget.Nom} : {texte}";
        _message.Visibility = Visibility.Visible;
    }

    public void Remplir()
    {
        _cases.Children.Clear();
        foreach (var widget in _etagere.Montres)
        {
            var visuel = widget is WidgetPose pose ? CaseMiniature(pose) : CasePastille(widget);
            var nom = new TextBlock
            {
                Text = widget.Nom,
                FontSize = 12,
                Foreground = Verre.Doux,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Margin = new Thickness(0, 7, 0, 0),
            };
            var cas = new StackPanel
            {
                Margin = new Thickness(_cases.Children.Count == 0 ? 0 : 26, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = Brushes.Transparent,
                Children = { visuel, nom },
            };
            // Clic droit sur une case : les réglages du widget, posé ou non, allumé ou non.
            if (_etagere.AReglages(widget))
                cas.MouseRightButtonUp += (_, e) =>
                {
                    e.Handled = true;
                    _etagere.OuvrirReglages(widget.Id);
                };
            _cases.Children.Add(cas);
        }
        if (_cases.Children.Count == 0)
            _cases.Children.Add(new TextBlock { Text = "Aucun widget pour l'instant.", FontSize = 14, Foreground = Verre.Doux });
    }

    private FrameworkElement CaseMiniature(WidgetPose widget)
    {
        var plaque = FenetreWidget.Plaque(widget, widget.CreerApercu(), new ScaleTransform(Miniature, Miniature));
        _etagere.Apparence(widget).SansFlou().Appliquer(plaque);
        plaque.IsHitTestVisible = false;
        var mini = new Border
        {
            Child = plaque,
            Background = Brushes.Transparent,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
        };
        if (_etagere.EstAllume(widget))
        {
            // Déjà posé : estompé ; on le range en le glissant ici depuis le bureau.
            mini.Opacity = 0.32;
            return mini;
        }

        mini.Cursor = System.Windows.Input.Cursors.Hand;
        (double X, double Y)? appui = null;
        System.Windows.Point prise = default;
        var glisse = false;
        void Finir(bool annuler)
        {
            var etait = glisse;
            appui = null;
            glisse = false;
            mini.Opacity = 1;
            if (mini.IsMouseCaptured) mini.ReleaseMouseCapture();
            if (etait) _etagere.FinGlisser(annuler);
        }
        mini.MouseLeftButtonDown += (_, e) =>
        {
            appui = Natif.Curseur();
            prise = e.GetPosition(mini);
            mini.CaptureMouse();
            e.Handled = true;
        };
        mini.MouseMove += (_, _) =>
        {
            if (appui is not { } a) return;
            if (!glisse)
            {
                var (x, y) = Natif.Curseur();
                if (Math.Abs(x - a.X) < Seuil && Math.Abs(y - a.Y) < Seuil) return;
                glisse = true;
                mini.Opacity = 0; // la case se vide le temps du glisser
                _etagere.DebutGlisserDepuisEtagere(widget, prise.X / mini.ActualWidth, prise.Y / mini.ActualHeight);
                return;
            }
            _etagere.Glisser();
        };
        mini.MouseLeftButtonUp += (_, _) => Finir(annuler: false);
        mini.LostMouseCapture += (_, _) => Finir(annuler: false);
        return mini;
    }

    private FrameworkElement CasePastille(Coeur.Modules.IWidget widget)
    {
        var allume = _etagere.EstAllume(widget);
        var contenu = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (widget is IPastille { Icone: { } icone })
            contenu.Children.Add(new Path
            {
                Data = Geometry.Parse(icone),
                Stroke = Verre.Texte,
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 10, 0),
            });
        if (widget is IPastille { Raccourci: { } raccourci })
            foreach (var touche in raccourci.Split('+'))
                contenu.Children.Add(Verre.Touche(touche));
        contenu.Children.Add(new Ellipse
        {
            Width = 7,
            Height = 7,
            Margin = new Thickness(4, 0, 0, 0),
            Fill = allume ? Verre.Ok : Verre.Eteint,
            Effect = allume ? new DropShadowEffect { Color = Color.FromRgb(0x7C, 0xE0, 0xB5), BlurRadius = 6, ShadowDepth = 0 } : null,
        });
        var pastille = new Border
        {
            Padding = new Thickness(14, 10, 14, 10),
            CornerRadius = new CornerRadius(Verre.Rayon),
            Background = Verre.Survol,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = allume ? "Allumé : clic pour l'éteindre" : "Éteint : clic pour l'allumer",
            Child = contenu,
        };
        pastille.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            _etagere.BasculerPastille(widget);
        };
        return pastille;
    }
}
