using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// La tête fermée d'un dossier (maquette bureau, « Chemise », 152 × 118) : une chemise teintée à
/// onglet, d'où dépassent les 3 premières icônes, et devant, une face de verre qui porte le nom et
/// le nombre. Au survol, la face bascule, les icônes se lèvent, et l'onglet se remplit de la
/// couleur du dossier pendant le délai. Les animations ne tournent que pendant ces changements.
/// </summary>
internal sealed class Chemise : Canvas
{
    public const double Largeur = 152, Hauteur = 118;
    private const double LargeurOnglet = 62, HauteurFace = 62;
    private static readonly Color Sombre = Color.FromRgb(0x16, 0x18, 0x1E);
    private static readonly Duration Bascule = TimeSpan.FromMilliseconds(300);
    private static readonly IEasingFunction Douce = new CubicEase { EasingMode = EasingMode.EaseOut };

    // Les trois icônes : place, rotation au repos, levée et rotation au survol (maquette .pap).
    private static readonly (double X, double Y, double Repos, double Leve, double Penche)[] Papiers =
        [(16, 22, -9, -8, -14), (56, 18, -1, -12, 0), (96, 22, 8, -8, 13)];

    /// <summary>Le fond d'écran flouté sous l'onglet et le dos (backdrop-filter de la maquette).</summary>
    private readonly Image _fond = new() { Width = Largeur, Height = Hauteur, Stretch = Stretch.Fill };
    private readonly Border _onglet = new();
    private readonly Border _attente = new() { HorizontalAlignment = HorizontalAlignment.Left, Width = 0, Opacity = 0.9 };
    private readonly Border _dos = new();
    private readonly Canvas _papiers = new() { Width = Largeur, Height = Hauteur, Background = Brushes.Transparent };
    private readonly Border[] _cartes = new Border[3];
    private readonly Image[] _images = new Image[3];
    private readonly ScaleTransform _bascule = new(1, 1);
    private readonly TextBlock _nom = new() { FontSize = 15, FontWeight = FontWeights.Medium, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _nombre = new() { FontSize = 13, Foreground = Verre.Doux, Margin = new Thickness(8, 0, 0, 0) };
    private bool _survol;

    public Chemise()
    {
        Width = Largeur;
        Height = Hauteur;

        _fond.Clip = new GeometryGroup
        {
            Children =
            {
                Geometry.Parse("M0,16 V7 A7,7 0 0 1 7,0 H55 A7,7 0 0 1 62,7 V16 Z"),
                Geometry.Parse("M0,12 H144 A8,8 0 0 1 152,20 V110 A8,8 0 0 1 144,118 H8 A8,8 0 0 1 0,110 Z"),
            },
        };
        Children.Add(_fond);

        var fondOnglet = new Grid { Width = LargeurOnglet, Height = 16, Children = { _onglet, _attente } };
        fondOnglet.Clip = Geometry.Parse("M0,16 V7 A7,7 0 0 1 7,0 H55 A7,7 0 0 1 62,7 V16 Z");
        Children.Add(fondOnglet);

        _dos.Width = Largeur;
        _dos.Height = Hauteur - 12;
        _dos.CornerRadius = new CornerRadius(0, 8, 8, 8);
        _dos.BorderThickness = new Thickness(1);
        _dos.BorderBrush = Gel(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
        SetTop(_dos, 12);
        Children.Add(_dos);

        for (var i = 0; i < 3; i++)
        {
            var (x, y, repos, _, _) = Papiers[i];
            _images[i] = new Image { Width = 30, Height = 30 };
            RenderOptions.SetBitmapScalingMode(_images[i], BitmapScalingMode.HighQuality);
            _cartes[i] = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(8),
                Background = Gel(Color.FromArgb(0xEB, 0x1E, 0x21, 0x29)),
                BorderBrush = Gel(Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF)),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 4, Direction = 270, Opacity = 0.35, Color = Colors.Black },
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new TransformGroup { Children = { new RotateTransform(repos), new TranslateTransform() } },
                Child = _images[i],
            };
            SetLeft(_cartes[i], x);
            SetTop(_cartes[i], y);
            _papiers.Children.Add(_cartes[i]);
        }
        Children.Add(_papiers);
        Children.Add(Face());
    }

    /// <summary>
    /// La face de verre. Le flou de la maquette (ce qui est derrière la face) est rendu ici : les
    /// icônes, floutées, vues à travers ; le fond d'écran, lui, passe tel quel.
    /// </summary>
    private Border Face()
    {
        var flou = new Rectangle
        {
            Fill = new VisualBrush(_papiers)
            {
                Viewbox = new Rect(0, Hauteur - HauteurFace, Largeur, HauteurFace),
                ViewboxUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.Fill,
            },
            Effect = new BlurEffect { Radius = 14 },
        };
        var verre = new Border
        {
            Background = new LinearGradientBrush(Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF), 90),
        };
        var texte = new DockPanel
        {
            Margin = new Thickness(12, 0, 12, 10),
            VerticalAlignment = VerticalAlignment.Bottom,
            Effect = new DropShadowEffect { BlurRadius = 2, ShadowDepth = 1, Direction = 270, Opacity = 0.4, Color = Colors.Black },
        };
        DockPanel.SetDock(_nombre, Dock.Right);
        _nombre.VerticalAlignment = VerticalAlignment.Bottom;
        _nom.VerticalAlignment = VerticalAlignment.Bottom;
        texte.Children.Add(_nombre);
        texte.Children.Add(_nom);

        var contenu = new Grid
        {
            Background = Gel(Color.FromArgb(0x66, Sombre.R, Sombre.G, Sombre.B)),
            Clip = new RectangleGeometry(new Rect(0, 0, Largeur, HauteurFace), 8, 8),
            Children = { flou, verre },
        };
        var face = new Border
        {
            Width = Largeur,
            Height = HauteurFace,
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = new LinearGradientBrush(
                [new GradientStop(Color.FromArgb(0x57, 0xFF, 0xFF, 0xFF), 0), new GradientStop(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF), 0.12)], 90),
            RenderTransformOrigin = new Point(0.5, 1),
            RenderTransform = _bascule,
            Child = new Grid { Children = { contenu, texte } },
        };
        TextElement.SetForeground(face, Verre.Texte);
        TextElement.SetFontFamily(face, Verre.Police);
        SetTop(face, Hauteur - HauteurFace);
        return face;
    }

    /// <summary>
    /// Nom, nombre d'icônes, les 3 premières icônes, la couleur du dossier, et l'opacité de sa
    /// teinte (réglage « Opacité » de la plaque, 0 à 1) : à l'opacité par défaut, la teinte de la
    /// maquette ; à 0, le fond flouté seul ; plus haut, la teinte couvre davantage.
    /// </summary>
    public void Remplir(string nom, int nombre, IReadOnlyList<ImageSource?> icones, Color couleur, double opacite)
    {
        var k = opacite / (Coeur.Modules.Plaque.Opacite.Defaut / 100);
        _nom.Text = nom;
        _nombre.Text = nombre.ToString();
        for (var i = 0; i < 3; i++)
        {
            _cartes[i].Visibility = i < icones.Count ? Visibility.Visible : Visibility.Collapsed;
            _images[i].Source = i < icones.Count ? icones[i] : null;
        }
        _onglet.Background = Gel(Doser(Melange(couleur, 0.46, Sombre, 0.5), k));
        _attente.Background = Gel(couleur);
        _dos.Background = new LinearGradientBrush(Doser(Melange(couleur, 0.42, Sombre, 0.5), k), Doser(Melange(couleur, 0.22, Sombre, 0.55), k), 90);
    }

    /// <summary>
    /// Le morceau de fond d'écran flouté derrière la chemise (null : aucun, pendant qu'on la glisse
    /// ou si le fond ne se lit pas : la teinte seule reste).
    /// </summary>
    public void Fond(ImageSource? image) => _fond.Source = image;

    /// <summary>La souris est sur le dossier (ou sa liste est déroulée) : la face bascule, les icônes se lèvent.</summary>
    public void Survoler(bool survol)
    {
        if (_survol == survol) return;
        _survol = survol;
        Animer(_bascule, ScaleTransform.ScaleYProperty, survol ? 0.88 : 1);
        for (var i = 0; i < 3; i++)
        {
            var (_, _, repos, leve, penche) = Papiers[i];
            var transformations = ((TransformGroup)_cartes[i].RenderTransform).Children;
            Animer(transformations[0], RotateTransform.AngleProperty, survol ? penche : repos);
            Animer(transformations[1], TranslateTransform.YProperty, survol ? leve : 0);
        }
    }

    /// <summary>L'onglet se remplit pendant le délai avant le déroulé.</summary>
    public void Attendre(TimeSpan delai) =>
        _attente.BeginAnimation(WidthProperty, new DoubleAnimation(0, LargeurOnglet, delai));

    /// <summary>Liste déroulée : onglet plein.</summary>
    public void Remplie() => _attente.BeginAnimation(WidthProperty, new DoubleAnimation(LargeurOnglet, TimeSpan.Zero));

    /// <summary>Liste repliée : l'onglet se vide.</summary>
    public void Videe() => _attente.BeginAnimation(WidthProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(150)));

    private static void Animer(Animatable cible, DependencyProperty propriete, double vers) =>
        cible.BeginAnimation(propriete, new DoubleAnimation(vers, Bascule) { EasingFunction = Douce });

    /// <summary>
    /// color-mix(in srgb, couleur part%, rgba(fond, alphaFond)) de la maquette : mélange en couleurs
    /// prémultipliées, d'où une couleur un peu transparente.
    /// </summary>
    internal static Color Melange(Color couleur, double part, Color fond, double alphaFond)
    {
        var a = part + (1 - part) * alphaFond;
        byte Canal(byte c, byte f) => (byte)Math.Round((c * part + f * (1 - part) * alphaFond) / a);
        return Color.FromArgb((byte)Math.Round(a * 255), Canal(couleur.R, fond.R), Canal(couleur.G, fond.G), Canal(couleur.B, fond.B));
    }

    /// <summary>
    /// La couleur, son opacité multipliée par <paramref name="k"/> ; jamais tout à fait
    /// transparente : une fenêtre transparente laisse passer les clics.
    /// </summary>
    private static Color Doser(Color couleur, double k) =>
        Color.FromArgb((byte)Math.Clamp(Math.Round(couleur.A * k), 1, 255), couleur.R, couleur.G, couleur.B);

    internal static SolidColorBrush Gel(Color couleur)
    {
        var pinceau = new SolidColorBrush(couleur);
        pinceau.Freeze();
        return pinceau;
    }
}
