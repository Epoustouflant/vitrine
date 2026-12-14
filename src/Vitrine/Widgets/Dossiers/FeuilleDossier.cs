using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Vitrine.Coeur.Placement;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// La liste déroulée sous un dossier (maquette bureau, « Déroulé ») : verre flouté par Windows,
/// filet de la couleur du dossier en haut, une ligne par icône (vue Liste) ou une grille (vue
/// Icônes). Par-dessus ce qui est dessous, sans prendre le focus. Créée à l'ouverture, fermée au repli.
/// </summary>
internal sealed class FeuilleDossier : FenetreSansFocus
{
    public const double Largeur = 260;
    private const double Ecart = 6; // entre la chemise et la liste
    private const double MargeBas = 15;

    private readonly VueDossier _vue;
    private readonly Border _verre;
    private readonly Border _corps;
    private readonly ScrollViewer _defilement;

    public FeuilleDossier(VueDossier vue)
    {
        _vue = vue;
        Title = $"{vue.Dossier.Nom} : liste";
        SizeToContent = SizeToContent.Height;
        Width = Largeur;
        UseLayoutRounding = true;
        FontFamily = Verre.Police;
        Foreground = Verre.Texte;
        Opacity = 0;

        _defilement = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            PanningMode = PanningMode.VerticalOnly,
        };
        _corps = new Border { BorderThickness = new Thickness(0, 2, 0, 0), Padding = new Thickness(5, 5, 5, 6), Child = _defilement };
        _verre = new Border
        {
            CornerRadius = new CornerRadius(Verre.Rayon),
            Background = Chemise.Gel(Color.FromArgb(0xEE, 0x16, 0x18, 0x1E)),
            Child = _corps,
        };
        TextElement.SetFontFamily(_verre, Verre.Police);
        TextElement.SetForeground(_verre, Verre.Texte);
        Content = _verre;

        MouseEnter += (_, _) => _vue.Entrer();
        MouseLeave += (_, _) => _vue.Sortir();
        SourceInitialized += (_, _) => HwndSource.FromHwnd(Hwnd)?.AddHook(Recevoir);
    }

    public nint Hwnd => new WindowInteropHelper(this).EnsureHandle();

    /// <summary>Remplit la liste : (chemin, nom, icône) dans l'ordre du dossier.</summary>
    public void Remplir(IReadOnlyList<(string Chemin, string Nom, ImageSource? Icone)> elements, bool icones, Color couleur)
    {
        _corps.BorderBrush = Chemise.Gel(couleur);
        if (elements.Count == 0)
        {
            _defilement.Content = new TextBlock
            {
                Text = "Vide. Clic droit sur une icône d'un autre dossier : « Ranger dans ».",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                Foreground = Verre.Doux,
                Margin = new Thickness(6, 6, 6, 6),
            };
            return;
        }
        Panel liste = icones ? new WrapPanel() : new StackPanel();
        foreach (var (chemin, nom, icone) in elements)
            liste.Children.Add(icones ? Case(chemin, nom, icone) : Ligne(chemin, nom, icone));
        _defilement.Content = liste;
    }

    private Border Ligne(string chemin, string nom, ImageSource? icone)
    {
        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var image = new Image { Source = icone, Width = 22, Height = 22 };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var texte = new TextBlock
        {
            Text = nom,
            FontSize = 14,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
        };
        Grid.SetColumn(texte, 1);
        grille.Children.Add(image);
        grille.Children.Add(texte);
        return Element(chemin, nom, new Border { Height = 32, Padding = new Thickness(4, 0, 4, 0), Child = grille });
    }

    private Border Case(string chemin, string nom, ImageSource? icone)
    {
        var image = new Image { Source = icone, Width = 32, Height = 32, Margin = new Thickness(0, 6, 0, 5) };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var texte = new TextBlock
        {
            Text = nom,
            FontSize = 12,
            LineHeight = 15,
            MaxHeight = 30,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = Verre.Texte,
        };
        return Element(chemin, nom, new Border
        {
            Width = 83,
            Height = 76,
            Padding = new Thickness(4, 0, 4, 0),
            Child = new StackPanel { Children = { image, texte } },
        });
    }

    /// <summary>Clic : ouvre ; clic droit : menu de Windows et de Vitrine ; survol éclairé.</summary>
    private Border Element(string chemin, string nom, Border element)
    {
        element.CornerRadius = new CornerRadius(6);
        element.Background = Brushes.Transparent;
        element.ToolTip = nom;
        element.MouseEnter += (_, _) => element.Background = Chemise.Gel(Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF));
        element.MouseLeave += (_, _) => element.Background = Brushes.Transparent;
        element.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            _vue.OuvrirElement(chemin);
        };
        element.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            _vue.MenuElement(chemin, Hwnd);
        };
        return element;
    }

    /// <summary>
    /// Montre la liste sous la chemise (au-dessus si la place manque en bas), à la hauteur de son
    /// contenu, bornée par la zone de travail ; puis la fait paraître.
    /// </summary>
    public void Montrer(Cadre chemise, Ecran ecran, Apparence apparence)
    {
        var e = ecran.Echelle;
        var t = ecran.Travail;
        var dessous = (t.Bas - chemise.Bas) / e - Ecart - MargeBas;
        var dessus = (chemise.Y - t.Y) / e - Ecart - MargeBas;
        var enBas = dessous >= 240 || dessous >= dessus;
        MaxHeight = Math.Max(120, enBas ? dessous : dessus);
        var hwnd = Hwnd;
        // Posée d'abord sur son écran, pour en prendre l'échelle avant d'être mesurée.
        Natif.Placer(hwnd, new Cadre(chemise.X, chemise.Bas, 1, 1), avecTaille: false);
        Show();
        UpdateLayout();
        var h = ActualHeight * e;
        var x = Math.Clamp(chemise.X, t.X, Math.Max(t.X, t.Droite - Largeur * e));
        var y = enBas ? chemise.Bas + Ecart * e : chemise.Y - Ecart * e - h;
        var zone = new Cadre(x, y, Largeur * e, h);
        Natif.Placer(hwnd, zone, avecTaille: false);
        Habiller(hwnd, zone, apparence);
        Natif.SurLeBureau(hwnd); // reste visible après Win+D, comme la chemise
        Natif.AuDessus(hwnd);
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)));
    }

    /// <summary>
    /// Le verre de la plaque des widgets (même mécanisme que <see cref="FenetreWidget"/>) : fond
    /// d'écran flouté derrière la liste, teinte à l'opacité choisie ; fond illisible : le flou simple
    /// de Windows, sinon une teinte plus couvrante.
    /// </summary>
    private void Habiller(nint hwnd, Cadre zone, Apparence apparence)
    {
        var fond = apparence.Flou > 0 ? FondFlou.Rendre(zone, apparence.Flou) : null;
        var windows = apparence.Flou > 0 && fond is null && NatifVerre.Flouter(hwnd, FlouWindows.Simple);
        if (!windows) NatifVerre.Flouter(hwnd, FlouWindows.Aucun);
        NatifVerre.Arrondir(hwnd, windows ? Coeur.Modules.Plaque.CoinsDeWindows(apparence.Coins) : Coeur.Modules.CoinsWindows.Carres);
        (fond is null && !windows ? apparence.SansFlou() : apparence).Appliquer(_verre, 1, fond);
    }

    private nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        if (MenuShell.Transmettre(message, wParam, lParam, out var resultat))
        {
            traite = true;
            return resultat;
        }
        return 0;
    }
}
