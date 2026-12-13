using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>
/// La plaque d'un widget posé selon ses réglages communs (<see cref="Plaque"/>) : opacité et teinte
/// du verre, bordure, coins. Lue au gestionnaire, que le widget soit allumé ou non (miniature).
/// </summary>
internal sealed record Apparence(double Opacite, Color Teinte, bool Bordure, double Rayon)
{
    public static Apparence De(GestionnaireWidgets widgets, string id) => new(
        widgets.Valeur(id, Plaque.Opacite) / 100,
        (Color)ColorConverter.ConvertFromString(widgets.Valeur(id, Plaque.Teinte)),
        widgets.Valeur(id, Plaque.Bordure),
        Plaque.Rayon(widgets.Valeur(id, Plaque.Coins)));

    public void Appliquer(Border plaque)
    {
        var fond = new SolidColorBrush(Color.FromArgb((byte)Math.Round(Opacite * 255), Teinte.R, Teinte.G, Teinte.B));
        fond.Freeze();
        plaque.Background = fond;
        plaque.BorderBrush = Bordure ? Verre.Filet : Brushes.Transparent;
        plaque.CornerRadius = new CornerRadius(Rayon);
    }
}
