using System.Text.Json.Serialization;

namespace Vitrine.Coeur.Placement;

/// <summary>Un rectangle en pixels physiques, dans les coordonnées du bureau entier (tous écrans).</summary>
public readonly record struct Cadre(double X, double Y, double Largeur, double Hauteur)
{
    [JsonIgnore] public double Droite => X + Largeur;
    [JsonIgnore] public double Bas => Y + Hauteur;
    [JsonIgnore] public double CentreX => X + Largeur / 2;
    [JsonIgnore] public double CentreY => Y + Hauteur / 2;

    public bool Contient(double x, double y) => x >= X && x < Droite && y >= Y && y < Bas;

    /// <summary>Surface commune aux deux cadres (0 s'ils ne se touchent pas).</summary>
    public double Recouvrement(Cadre autre) =>
        Math.Max(0, Math.Min(Droite, autre.Droite) - Math.Max(X, autre.X))
        * Math.Max(0, Math.Min(Bas, autre.Bas) - Math.Max(Y, autre.Y));
}

/// <summary>
/// Un écran tel que Windows le décrit : son nom de périphérique (« \\.\DISPLAY1 »), sa zone, sa
/// zone de travail (sans la barre des tâches), en pixels physiques, et son échelle (DPI / 96).
/// </summary>
public sealed record Ecran(string Nom, Cadre Zone, Cadre Travail, double Echelle, bool Principal = false);
