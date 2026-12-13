using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Vitrine;

/// <summary>
/// Le verre des maquettes (docs/maquette/commun.css) : couleurs, plaques et petits éléments
/// partagés par l'étagère, les widgets et leur menu. WPF seul ne floute pas ce qui est derrière une
/// fenêtre : les widgets posés et le panneau de réglages demandent le flou à Windows
/// (<see cref="NatifVerre"/>) ; l'étagère et le menu, sans flou, gardent un verre plus couvrant.
/// </summary>
internal static class Verre
{
    public static readonly FontFamily Police = new("Bahnschrift, Segoe UI");

    public static readonly Brush Texte = Gel(Color.FromRgb(0xEE, 0xF1, 0xF5));
    public static readonly Brush Doux = Gel(Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF));
    public static readonly Brush Pale = Gel(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));
    public static readonly Brush Filet = Gel(Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF));
    public static readonly Brush FiletLeger = Gel(Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF));
    public static readonly Brush Ok = Gel(Color.FromRgb(0x7C, 0xE0, 0xB5));
    public static readonly Brush Eteint = Gel(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF));
    public static readonly Brush Survol = Gel(Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF));
    public static readonly Brush Choisi = Gel(Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF));

    /// <summary>Plaque d'un widget posé.</summary>
    public static readonly Brush Plaque = Gel(Color.FromArgb(0xC8, 0x16, 0x18, 0x1E));

    /// <summary>L'étagère et le menu, un peu plus sombres que les widgets.</summary>
    public static readonly Brush Etagere = Gel(Color.FromArgb(0xB0, 0x16, 0x18, 0x1E));
    public static readonly Brush Menu = Gel(Color.FromArgb(0xE6, 0x16, 0x18, 0x1E));

    public static readonly Brush Voile = Gel(Color.FromArgb(0x29, 0, 0, 0));

    public static Effect Ombre(double flou = 40, double profondeur = 14, double opacite = 0.4) =>
        new DropShadowEffect { BlurRadius = flou, ShadowDepth = profondeur, Direction = 270, Opacity = opacite, Color = Colors.Black };

    /// <summary>Une touche (« Alt », « Espace »), comme le kbd des maquettes.</summary>
    public static Border Touche(string nom) => new()
    {
        BorderBrush = Filet,
        BorderThickness = new Thickness(1, 1, 1, 2),
        CornerRadius = new CornerRadius(4),
        Padding = new Thickness(6, 1, 6, 1),
        Margin = new Thickness(0, 0, 6, 0),
        Background = Gel(Color.FromArgb(0x08, 0xFF, 0xFF, 0xFF)),
        Child = new TextBlock { Text = nom, FontSize = 12, Foreground = Texte, FontFamily = Police },
    };

    private static SolidColorBrush Gel(Color couleur)
    {
        var pinceau = new SolidColorBrush(couleur);
        pinceau.Freeze();
        return pinceau;
    }
}
