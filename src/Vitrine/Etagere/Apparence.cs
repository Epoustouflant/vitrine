using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>
/// La plaque d'un widget posé selon ses réglages communs (<see cref="Plaque"/>) : flou (en px),
/// opacité et teinte du verre, bordure, coins. Lue au gestionnaire, que le widget soit allumé ou
/// non (miniature).
/// </summary>
internal sealed record Apparence(double Flou, double Opacite, Color Teinte, bool Bordure, string Coins)
{
    public static Apparence De(GestionnaireWidgets widgets, string id) => De(widgets.EditeurDe(id));

    /// <summary>La plaque d'après des réglages qui la contiennent (<see cref="Plaque.Reglages"/>) : widget, étagère.</summary>
    public static Apparence De(IEditeurReglages reglages) => new(
        reglages.Valeur(Plaque.Flou),
        reglages.Valeur(Plaque.Opacite) / 100,
        (Color)ColorConverter.ConvertFromString(reglages.Valeur(Plaque.Teinte)),
        reglages.Valeur(Plaque.Bordure),
        reglages.Valeur(Plaque.Coins));

    /// <summary>La plaque d'après un éditeur de réglages (un dossier : flou et opacité, le reste par défaut).</summary>
    public static Apparence De(IEditeurReglages reglages) => new(
        reglages.Valeur(Plaque.Flou),
        reglages.Valeur(Plaque.Opacite) / 100,
        (Color)ColorConverter.ConvertFromString(reglages.Valeur(Plaque.Teinte)),
        reglages.Valeur(Plaque.Bordure),
        reglages.Valeur(Plaque.Coins));

    /// <summary>
    /// Habille la plaque WPF ; <paramref name="facteur"/> : l'échelle de la taille choisie (ou de la
    /// miniature), pour garder les coins à l'écran. <paramref name="flou"/> : le fond d'écran
    /// flouté derrière la plaque (<see cref="FondFlou"/>), sous la teinte ; null pour aucun.
    /// </summary>
    public void Appliquer(Border plaque, double facteur = 1, ImageSource? flou = null)
    {
        // Jamais tout à fait transparente : une fenêtre transparente laisse passer les clics.
        var alpha = (byte)Math.Max(1, Math.Round(Opacite * 255));
        var teinte = new SolidColorBrush(Color.FromArgb(alpha, Teinte.R, Teinte.G, Teinte.B));
        teinte.Freeze();
        if (flou is null) plaque.Background = teinte;
        else
        {
            var cadre = new Rect(0, 0, flou.Width, flou.Height);
            var dessin = new DrawingGroup();
            dessin.Children.Add(new ImageDrawing(flou, cadre));
            dessin.Children.Add(new GeometryDrawing(teinte, null, new RectangleGeometry(cadre)));
            var fond = new DrawingBrush(dessin) { Stretch = Stretch.Fill };
            fond.Freeze();
            plaque.Background = fond;
        }
        plaque.BorderBrush = Bordure ? Verre.Filet : Brushes.Transparent;
        // Divisé par l'échelle de la taille choisie : les coins restent à 4 ou 8 px à l'écran.
        plaque.CornerRadius = new CornerRadius(Plaque.Rayon(Coins) / facteur);
    }

    /// <summary>
    /// Flou demandé mais impossible (miniature de l'étagère, fond d'écran illisible et Windows qui
    /// refuse le sien) : une teinte trop légère rendrait le texte illisible, elle ne descend pas sous 75 %.
    /// </summary>
    public Apparence SansFlou() => Flou > 0 ? this with { Opacite = Math.Max(Opacite, 0.75) } : this;
}
