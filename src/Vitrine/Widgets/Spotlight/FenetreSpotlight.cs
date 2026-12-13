using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;
using Vitrine.Coeur.Spotlight;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// La barre de Spotlight (maquette <c>docs/maquette/spotlight.html</c>). Elle est dessinée aux
/// mesures de la maquette puis réduite selon sa taille (<see cref="TaillesBarre"/>), en pixels
/// logiques. Ses coins sont arrondis par Windows, flou compris. Elle prend le focus pour la frappe
/// et se cache dès qu'elle le perd.
/// </summary>
internal sealed class FenetreSpotlight : FenetreSansFocus
{
    // Couleurs de commun.css.
    private static readonly Brush Texte = Pinceau(0xEE, 0xF1, 0xF5);
    private static readonly Brush Doux = Pinceau(0x9A, 0xA3, 0xAF);
    private static readonly Brush Pale = Pinceau(0x5E, 0x66, 0x72);
    private static readonly Brush Laiton = Pinceau(0xD6, 0xB0, 0x6E);
    private static readonly Brush Filet = Pinceau(0xFF, 0xFF, 0xFF, 0x1F);
    private static readonly Brush Selection = Pinceau(0xFF, 0xFF, 0xFF, 0x21);
    private static readonly Geometry Loupe = Geometry.Parse("M10.5,4 A6.5,6.5 0 1 1 10.49,4 Z M15.5,15.5 L21,21");
    private static readonly Geometry Dossier = Geometry.Parse("M3,6 a2,2 0 0 1 2,-2 h4 l2,2 h8 a2,2 0 0 1 2,2 v9 a2,2 0 0 1 -2,2 H5 a2,2 0 0 1 -2,-2 z");

    private const double HauteurScene = 900, Largeur = 740, Haut = 170;

    /// <summary>Rayon des coins arrondis par Windows 11, en pixels logiques.</summary>
    private const double RayonWindows = 8;

    private readonly ScaleTransform _echelle = new(1, 1);
    private readonly Border _cadre;
    private readonly TextBox _saisie;
    private readonly TextBlock _invite;
    private readonly StackPanel _sources = new() { Orientation = Orientation.Horizontal };
    private readonly Border _bandeau;
    private readonly TextBlock _bandeauTexte;
    private readonly Button _bandeauBouton;
    private readonly StackPanel _liste = new();
    private readonly ScrollViewer _defilement;
    private readonly List<(Resultat Resultat, Border Ligne)> _lignes = [];
    private readonly IconesShell _icones = new();
    private int _choisi = -1;
    private Action? _remede;

    public FenetreSpotlight()
    {
        PrendLeFocus = true;
        Title = "Spotlight";
        Topmost = true;
        SizeToContent = SizeToContent.Height;
        FontFamily = (FontFamily)System.Windows.Application.Current.Resources["Police"];
        Foreground = Texte;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);

        _saisie = new TextBox
        {
            FontSize = 30, FontWeight = FontWeights.Light, Foreground = Texte, CaretBrush = Laiton,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center, SelectionBrush = Laiton,
        };
        _saisie.TextChanged += (_, _) =>
        {
            _invite!.Visibility = _saisie.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            TexteChange?.Invoke(_saisie.Text);
        };
        _invite = new TextBlock
        {
            Text = "Fichiers, dossiers, applis", FontSize = 30, FontWeight = FontWeights.Light, Foreground = Pale,
            IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0),
        };
        var loupe = new Path
        {
            Data = Loupe, Stroke = Doux, StrokeThickness = 2, Width = 22, Height = 22, Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0),
        };
        var champ = new Grid();
        champ.Children.Add(_invite);
        champ.Children.Add(_saisie);
        var saisie = new DockPanel { Margin = new Thickness(20, 16, 20, 14) };
        DockPanel.SetDock(loupe, Dock.Left);
        saisie.Children.Add(loupe);
        saisie.Children.Add(champ);

        _sources.Margin = new Thickness(20, 0, 20, 12);

        _bandeauTexte = new TextBlock
        {
            FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Pinceau(0xFF, 0xD2, 0x7A),
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
        };
        _bandeauBouton = BoutonClair();
        _bandeauBouton.Click += (_, _) => _remede?.Invoke();
        var bandeau = new DockPanel();
        DockPanel.SetDock(_bandeauBouton, Dock.Right);
        bandeau.Children.Add(_bandeauBouton);
        bandeau.Children.Add(_bandeauTexte);
        _bandeau = new Border
        {
            Margin = new Thickness(20, 14, 20, 6), Padding = new Thickness(16, 12, 16, 12), CornerRadius = new CornerRadius(10),
            Background = Pinceau(0xFF, 0xB0, 0x20, 0x24), Child = bandeau, Visibility = Visibility.Collapsed,
        };

        _liste.Margin = new Thickness(8, 6, 8, 8);
        // 560 : trois groupes de trois lignes sans défiler.
        _defilement = new ScrollViewer
        {
            MaxHeight = 560, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = _liste, Focusable = false,
        };

        var pile = new StackPanel();
        pile.Children.Add(saisie);
        pile.Children.Add(_sources);
        pile.Children.Add(new Border { Height = 1, Background = Filet });
        pile.Children.Add(_bandeau);
        pile.Children.Add(_defilement);

        Content = _cadre = new Border
        {
            Width = Largeur,
            Background = Pinceau(0x16, 0x18, 0x1E, 0x75),
            BorderBrush = Pinceau(0xFF, 0xFF, 0xFF, 0x29),
            BorderThickness = new Thickness(1),
            LayoutTransform = _echelle,
            Child = pile,
        };

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            NatifSpotlight.RenduLogiciel(hwnd);
            NatifSpotlight.Flouter(hwnd);
            NatifSpotlight.Arrondir(hwnd);
        };
        PreviewKeyDown += Touche;
    }

    /// <summary>Le texte tapé a changé.</summary>
    public event Action<string>? TexteChange;

    /// <summary>Tab ou Maj+Tab : +1 ou -1.</summary>
    public event Action<int>? FiltreChange;

    /// <summary>Un résultat est choisi, avec le geste (Entrée, Ctrl+Entrée, Ctrl+C, clic).</summary>
    public event Action<Resultat, Geste>? Choisi;

    /// <summary>Échap, ou la barre perd le focus.</summary>
    public event Action? Fermee;

    /// <summary>
    /// Montre la barre sur l'écran donné (pixels physiques), vide, le focus dans la saisie ;
    /// <paramref name="facteur"/> réduit les mesures de la maquette.
    /// </summary>
    public void Montrer(System.Drawing.Rectangle ecran, double facteur)
    {
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        var y = ecran.Y + (int)(ecran.Height * Haut / HauteurScene);
        // D'abord sur le bon écran (WPF y prend sa résolution), puis à la taille voulue.
        NatifSpotlight.Placer(hwnd, ecran.X + ecran.Width / 4, y);
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        _echelle.ScaleX = _echelle.ScaleY = facteur;
        // Le filet suit l'arrondi de Windows, quelle que soit la taille.
        _cadre.CornerRadius = new CornerRadius(RayonWindows / facteur);
        Width = Largeur * facteur;
        var x = ecran.X + (int)((ecran.Width - Largeur * facteur * dpi) / 2);

        _saisie.Text = "";
        Show();
        NatifSpotlight.Placer(hwnd, x, y);
        Activate();
        _saisie.Focus();
        Keyboard.Focus(_saisie);
    }

    /// <summary>Les filtres que Tab parcourt, celui choisi en clair.</summary>
    public void AfficherFiltres(IReadOnlyList<string> filtres, string choisi)
    {
        _sources.Children.Clear();
        foreach (var f in filtres)
        {
            var on = f == choisi;
            _sources.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(7), Padding = new Thickness(11, 4, 11, 4), Margin = new Thickness(0, 0, 6, 0),
                Background = on ? Pinceau(0xFF, 0xFF, 0xFF, 0x24) : Brushes.Transparent,
                Child = new TextBlock { Text = f, FontSize = 13, Foreground = on ? Texte : Pinceau(0xFF, 0xFF, 0xFF, 0xB3) },
            });
        }
    }

    /// <summary>
    /// Affiche des groupes de résultats. <paramref name="recherche"/> sert au surlignage ;
    /// <paramref name="vide"/> s'affiche s'il n'y a rien (null : rien du tout).
    /// </summary>
    public void AfficherResultats(IReadOnlyList<GroupeResultats> groupes, string recherche, string? vide, bool applisSeules = false)
    {
        _liste.Children.Clear();
        _lignes.Clear();
        foreach (var groupe in groupes)
        {
            var titre = applisSeules && groupe.Nom == SourceApplis.Applis ? "Applis (menu Démarrer)" : groupe.Nom;
            _liste.Children.Add(new TextBlock
            {
                Text = titre, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Pinceau(0xFF, 0xFF, 0xFF, 0x80),
                Margin = new Thickness(12, 10, 12, 4),
            });
            foreach (var r in groupe.Resultats)
            {
                var ligne = Ligne(r, recherche, _lignes.Count);
                _lignes.Add((r, ligne));
                _liste.Children.Add(ligne);
            }
        }
        if (_lignes.Count == 0 && vide is not null)
            _liste.Children.Add(new TextBlock { Text = vide, FontSize = 14, Foreground = Doux, Margin = new Thickness(12, 10, 12, 8) });
        _liste.Visibility = _liste.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Choisir(_lignes.Count > 0 ? 0 : -1);
        _defilement.ScrollToTop();
    }

    /// <summary>Bandeau d'erreur (« Everything est fermé »), avec un bouton s'il y a un remède.</summary>
    public void AfficherPanne(string? message, string? libelleRemede = null, Action? remede = null)
    {
        _bandeau.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        _bandeauTexte.Text = message ?? "";
        _remede = remede;
        _bandeauBouton.Content = libelleRemede;
        _bandeauBouton.Visibility = remede is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private Border Ligne(Resultat r, string recherche, int index)
    {
        var nom = new TextBlock { FontSize = 16, TextTrimming = TextTrimming.CharacterEllipsis };
        var nomMarque = Remplir(nom, r.Titre, recherche);
        var chemin = new TextBlock
        {
            FontSize = 12.5, Foreground = Pinceau(0xFF, 0xFF, 0xFF, 0xA8), TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 1, 0, 0),
        };
        // Comme la maquette : le chemin n'est surligné que si le nom ne l'est pas.
        Remplir(chemin, r.Detail, nomMarque ? "" : recherche);
        var textes = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) };
        textes.Children.Add(nom);
        textes.Children.Add(chemin);

        var info = new TextBlock
        {
            FontSize = 12.5, Foreground = Pinceau(0xFF, 0xFF, 0xFF, 0x80), VerticalAlignment = VerticalAlignment.Center,
            Text = r.Info ?? "", Tag = r.Info ?? "",
        };

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icone = Icone(r);
        Grid.SetColumn(textes, 1);
        Grid.SetColumn(info, 2);
        grille.Children.Add(icone);
        grille.Children.Add(textes);
        grille.Children.Add(info);

        var ligne = new Border
        {
            CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 7, 12, 7), Child = grille,
            Background = Brushes.Transparent, Cursor = Cursors.Hand,
        };
        ligne.MouseEnter += (_, _) => Choisir(index);
        ligne.MouseLeftButtonUp += (_, _) => Choisi?.Invoke(r, Geste.Entree);
        return ligne;
    }

    private FrameworkElement Icone(Resultat r)
    {
        var boite = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(7), VerticalAlignment = VerticalAlignment.Center };
        switch (r.Genre)
        {
            case Genre.Appli when _icones.Appli(r.Cle, 48) is { } image:
                boite.Child = new Image { Source = image, Width = 28, Height = 28 };
                break;
            case Genre.Dossier:
                boite.Background = Pinceau(0xFF, 0xC8, 0x5A, 0x29);
                boite.Child = new Path { Data = Dossier, Fill = Pinceau(0xF3, 0xC4, 0x5A), Width = 16, Height = 16, Stretch = Stretch.Uniform };
                break;
            default:
                var sigle = r.Genre == Genre.Fichier ? r.Extension : Initiales(r.Titre);
                if (sigle.Length == 0) sigle = "·"; // fichier sans extension
                boite.Background = Pinceau(0xFF, 0xFF, 0xFF, 0x12);
                boite.Child = new TextBlock
                {
                    Text = sigle.Length > 4 ? sigle[..4] : sigle, FontSize = sigle.Length > 3 ? 10 : 12, FontWeight = FontWeights.Bold,
                    FontStretch = FontStretches.Condensed, Foreground = Doux,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                };
                break;
        }
        return boite;
    }

    private static string Initiales(string nom) =>
        string.Concat(nom.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(m => char.ToUpperInvariant(m[0])));

    /// <summary>Remplit le texte, termes cherchés en laiton ; vrai si un terme y est.</summary>
    private static bool Remplir(TextBlock bloc, string texte, string recherche)
    {
        var marque = false;
        foreach (var s in Correspondance.Segments(texte, recherche))
        {
            var run = new Run(s.Texte);
            if (s.Marque)
            {
                run.Foreground = Laiton;
                run.FontWeight = FontWeights.SemiBold;
                marque = true;
            }
            bloc.Inlines.Add(run);
        }
        return marque;
    }

    private void Choisir(int index)
    {
        if (_choisi >= 0 && _choisi < _lignes.Count) Marquer(_choisi, false);
        _choisi = index;
        if (_choisi < 0) return;
        Marquer(_choisi, true);
        _lignes[_choisi].Ligne.BringIntoView();
    }

    private void Marquer(int index, bool choisi)
    {
        var ligne = _lignes[index].Ligne;
        ligne.Background = choisi ? Selection : Brushes.Transparent;
        var info = (TextBlock)((Grid)ligne.Child).Children[2];
        info.Text = choisi ? "Entrée" : (string)info.Tag;
        info.Foreground = choisi ? Texte : Pinceau(0xFF, 0xFF, 0xFF, 0x80);
    }

    private void Touche(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        switch (e.Key)
        {
            case Key.Escape:
                Fermee?.Invoke();
                break;
            case Key.Down when _lignes.Count > 0:
                Choisir((_choisi + 1) % _lignes.Count);
                break;
            case Key.Up when _lignes.Count > 0:
                Choisir((_choisi - 1 + _lignes.Count) % _lignes.Count);
                break;
            case Key.Tab:
                FiltreChange?.Invoke(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1);
                break;
            case Key.Enter when _choisi >= 0:
                Choisi?.Invoke(_lignes[_choisi].Resultat, ctrl ? Geste.CtrlEntree : Geste.Entree);
                break;
            case Key.Enter when _remede is not null:
                _remede();
                break;
            case Key.C when ctrl && _choisi >= 0 && _saisie.SelectionLength == 0:
                Choisi?.Invoke(_lignes[_choisi].Resultat, Geste.CtrlC);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (IsVisible) Fermee?.Invoke();
    }

    private static Button BoutonClair()
    {
        var gabarit = new ControlTemplate(typeof(Button));
        var fond = new FrameworkElementFactory(typeof(Border));
        fond.SetValue(Border.BackgroundProperty, Texte);
        fond.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        fond.SetValue(Border.PaddingProperty, new Thickness(14, 7, 14, 7));
        var contenu = new FrameworkElementFactory(typeof(ContentPresenter));
        fond.AppendChild(contenu);
        gabarit.VisualTree = fond;
        return new Button
        {
            Template = gabarit, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Pinceau(0x15, 0x17, 0x1C),
            Cursor = Cursors.Hand, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Focusable = false,
        };
    }

    private static SolidColorBrush Pinceau(byte r, byte g, byte b, byte a = 0xFF)
    {
        var p = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        p.Freeze();
        return p;
    }
}
