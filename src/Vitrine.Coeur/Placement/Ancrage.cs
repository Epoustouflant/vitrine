namespace Vitrine.Coeur.Placement;

public enum Coin { HautGauche, HautDroite, BasGauche, BasDroite }

/// <summary>
/// Où un widget est posé : l'écran, le coin de sa zone de travail auquel il se tient, et son écart
/// à ce coin, en pixels logiques (DIP), compté vers l'intérieur de l'écran. Ainsi un widget en haut
/// à droite reste en haut à droite quand la résolution ou l'échelle change.
/// </summary>
public sealed class Ancrage
{
    /// <summary>Nom de périphérique de l'écran (« \\.\DISPLAY1 »).</summary>
    public string Ecran { get; set; } = "";

    /// <summary>Zone de l'écran au moment du placement : le retrouve si Windows le renumérote.</summary>
    public Cadre ZoneEcran { get; set; }

    public Coin Coin { get; set; }
    public double EcartX { get; set; }
    public double EcartY { get; set; }
}
