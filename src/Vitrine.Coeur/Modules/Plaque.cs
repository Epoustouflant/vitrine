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
    /// Flou gaussien du fond d'écran derrière la plaque, en pixels (0 : pas de flou, le fond net).
    /// Le socle le calcule lui-même, une fois, sur le fond d'écran : sans voile laiteux, à 0 %
    /// d'opacité on voit le fond flouté seul.
    /// </summary>
    public static readonly ReglageNombre Flou = new("verre.flou", "Flou", Groupe, defaut: 20, min: 0, max: 40, pas: 2, unite: "px")
    {
        Aide = "Floute le fond d'écran derrière le widget ; 0 : pas de flou",
    };

    /// <summary>
    /// Opacité de la teinte : sur le flou, 45 % comme la maquette ; ramener le flou à 0 la remet à
    /// 80 %, le verre d'avant le flou (<see cref="OpaciteDe"/>), et le remettre, à 45 %.
    /// </summary>
    public static readonly ReglageNombre Opacite =
        new("verre.opacite", "Opacité", Groupe, defaut: 45, min: 0, max: 100, pas: 5, unite: "%");

    /// <summary>
    /// Teintes assez soutenues pour se voir à 45 % sur un fond flouté, assez
    /// sombres pour que le texte clair des widgets reste lisible : graphite, nuit, forêt, brou,
    /// prune, vin, ardoise.
    /// </summary>
    public static readonly ReglageCouleur Teinte = new("verre.teinte", "Teinte", Groupe, "#16181E",
        ["#16181E", "#123A6E", "#145233", "#5C3512", "#4A2366", "#6B1C2C", "#3E5C6E"]);

    public static readonly ReglageInterrupteur Bordure = new("verre.bordure", "Bordure", Groupe, defaut: true);

    public static readonly ReglageChoix Coins = new("verre.coins", "Coins", Groupe,
        [new Option("carres", "Carrés"), new Option("arrondis", "Arrondis")], "arrondis");

    /// <summary>L'opacité qui va avec le flou (mis ou à 0), reprise quand il passe par 0.</summary>
    public static double OpaciteDe(double flou) => flou > 0 ? Opacite.Defaut : 80;

    /// <summary>
    /// Le flou vient de passer de <paramref name="avant"/> à <paramref name="apres"/> : l'opacité à
    /// reprendre s'il a été mis ou ramené à 0, sinon null (l'opacité choisie reste). Même règle
    /// pour toute plaque (widget, étagère, dossier).
    /// </summary>
    public static double? OpaciteApresFlou(double avant, double apres) =>
        OpaciteDe(avant) != OpaciteDe(apres) ? OpaciteDe(apres) : null;

    public static readonly IReadOnlyList<Reglage> Reglages = [Flou, Opacite, Teinte, Bordure, Coins];

    /// <summary>
    /// Rayon des coins de la plaque, en pixels logiques : ceux que Windows 11 donne aux autres verres
    /// de l'app, floutés par lui (4 ou 8 px), pour que tous les verres aient les mêmes coins.
    /// </summary>
    public static double Rayon(string coins) => CoinsDeWindows(coins) == CoinsWindows.Petits ? 4 : 8;

    /// <summary>
    /// Les coins demandés à Windows 11 pour une fenêtre floutée par lui : il arrondit le flou lui-même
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
