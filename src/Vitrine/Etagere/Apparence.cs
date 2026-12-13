using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>
/// La plaque d'un widget posé selon ses réglages communs (<see cref="Plaque"/>) : flou, opacité et
/// teinte du verre, bordure, coins. Lue au gestionnaire, que le widget soit allumé ou non (miniature).
/// </summary>
internal sealed record Apparence(bool Flou, double Opacite, Color Teinte, bool Bordure, string Coins)
{
    public static Apparence De(GestionnaireWidgets widgets, string id) => new(
        widgets.Valeur(id, Plaque.Flou),
        widgets.Valeur(id, Plaque.Opacite) / 100,
        (Color)ColorConverter.ConvertFromString(widgets.Valeur(id, Plaque.Teinte)),
        widgets.Valeur(id, Plaque.Bordure),
        widgets.Valeur(id, Plaque.Coins));

    /// <summary>
    /// Habille la plaque WPF ; <paramref name="facteur"/> : l'échelle de la taille choisie (ou de la
    /// miniature), pour garder les coins de Windows à l'écran.
    /// </summary>
    public void Appliquer(Border plaque, double facteur = 1)
    {
        // Jamais tout à fait transparente : une fenêtre transparente laisse passer les clics.
        var alpha = (byte)Math.Max(1, Math.Round(Opacite * 255));
        var fond = new SolidColorBrush(Color.FromArgb(alpha, Teinte.R, Teinte.G, Teinte.B));
        fond.Freeze();
        plaque.Background = fond;
        plaque.BorderBrush = Bordure ? Verre.Filet : Brushes.Transparent;
        // Divisé par l'échelle de la taille choisie : les coins restent à 4 ou 8 px à l'écran.
        plaque.CornerRadius = new CornerRadius(Plaque.Rayon(Coins) / facteur);
    }

    /// <summary>
    /// Sans flou (miniature de l'étagère, ou Windows qui le refuse), une teinte trop légère rendrait
    /// le texte illisible : elle ne descend pas sous 75 %.
    /// </summary>
    public Apparence SansFlou() => Flou ? this with { Opacite = Math.Max(Opacite, 0.75) } : this;
}
