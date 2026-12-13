namespace Vitrine.Coeur.Modules;

/// <summary>
/// Réglages communs à tous les widgets posés : la plaque de verre que le socle dessine autour de
/// leur contenu. Chaque widget a les siens (retenus avec ses réglages, clés « verre.* ») ; le
/// widget n'a rien à faire, le socle les applique. Groupe « Plaque », en fin de panneau.
/// </summary>
public static class Plaque
{
    public const string Groupe = "Plaque";

    /// <summary>
    /// Flou acrylique de Windows derrière la plaque (le verre des maquettes). Les coins sont alors
    /// ceux que Windows 11 sait arrondir (<see cref="CoinsDeWindows"/>) : 4 ou 8 px, pas plus.
    /// </summary>
    public static readonly ReglageInterrupteur Flou = new("verre.flou", "Flou", Groupe, defaut: true)
    {
        Aide = "Floute ce qui est derrière le widget, comme un verre dépoli",
    };

    /// <summary>
    /// Opacité de la teinte : sur le flou, 45 % comme la maquette ; couper le flou la remet à 80 %,
    /// le verre d'avant le flou (<see cref="OpaciteDe"/>), et le rallumer à 45 %.
    /// </summary>
    public static readonly ReglageNombre Opacite =
        new("verre.opacite", "Opacité", Groupe, defaut: 45, min: 0, max: 100, pas: 5, unite: "%");

    /// <summary>
    /// Teintes assez soutenues pour se voir à 45 % sur le flou de Windows (déjà sombre), assez
    /// sombres pour que le texte clair des widgets reste lisible : graphite, nuit, forêt, brou,
    /// prune, vin, ardoise.
    /// </summary>
    public static readonly ReglageCouleur Teinte = new("verre.teinte", "Teinte", Groupe, "#16181E",
        ["#16181E", "#123A6E", "#145233", "#5C3512", "#4A2366", "#6B1C2C", "#3E5C6E"]);

    public static readonly ReglageInterrupteur Bordure = new("verre.bordure", "Bordure", Groupe, defaut: true);

    public static readonly ReglageChoix Coins = new("verre.coins", "Coins", Groupe,
        [new Option("carres", "Carrés"), new Option("arrondis", "Arrondis")], "arrondis");

    /// <summary>L'opacité qui va avec le flou (allumé ou coupé), reprise quand on le bascule.</summary>
    public static double OpaciteDe(bool flou) => flou ? Opacite.Defaut : 80;

    public static readonly IReadOnlyList<Reglage> Reglages = [Flou, Opacite, Teinte, Bordure, Coins];

    /// <summary>
    /// Rayon des coins de la plaque, en pixels logiques : ceux que Windows 11 sait donner au flou
    /// (4 ou 8 px), avec ou sans flou, pour que tous les verres de l'app aient les mêmes coins.
    /// </summary>
    public static double Rayon(string coins) => CoinsDeWindows(coins) == CoinsWindows.Petits ? 4 : 8;

    /// <summary>
    /// Les coins demandés à Windows 11 pour une fenêtre floutée : il arrondit le flou lui-même
    /// (une découpe de la fenêtre le laisserait déborder en carré), à 4 ou 8 px seulement.
    /// </summary>
    public static CoinsWindows CoinsDeWindows(string coins) => coins == "carres" ? CoinsWindows.Petits : CoinsWindows.Arrondis;
}

/// <summary>DWMWA_WINDOW_CORNER_PREFERENCE de Windows 11.</summary>
public enum CoinsWindows
{
    ParDefaut = 0,
    Carres = 1,
    Arrondis = 2,
    Petits = 3,
}
