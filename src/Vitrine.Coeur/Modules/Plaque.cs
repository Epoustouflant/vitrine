namespace Vitrine.Coeur.Modules;

/// <summary>
/// Réglages communs à tous les widgets posés : la plaque de verre que le socle dessine autour de
/// leur contenu. Chaque widget a les siens (retenus avec ses réglages, clés « verre.* ») ; le
/// widget n'a rien à faire, le socle les applique. Groupe « Plaque », en fin de panneau.
/// </summary>
public static class Plaque
{
    public const string Groupe = "Plaque";

    public static readonly ReglageNombre Opacite =
        new("verre.opacite", "Opacité", Groupe, defaut: 80, min: 20, max: 100, pas: 5, unite: "%");

    /// <summary>Teintes sombres seulement : le texte des widgets reste clair.</summary>
    public static readonly ReglageCouleur Teinte = new("verre.teinte", "Teinte", Groupe, "#16181E",
        ["#16181E", "#0E1A2B", "#14241D", "#2A1E14", "#241A2E", "#2B1418", "#000000"]);

    public static readonly ReglageInterrupteur Bordure = new("verre.bordure", "Bordure", Groupe, defaut: true);

    public static readonly ReglageChoix Coins = new("verre.coins", "Coins", Groupe,
        [new Option("carres", "Carrés"), new Option("arrondis", "Arrondis"), new Option("ronds", "Ronds")], "arrondis");

    public static readonly IReadOnlyList<Reglage> Reglages = [Opacite, Teinte, Bordure, Coins];

    /// <summary>Rayon des coins de la plaque, en pixels logiques.</summary>
    public static double Rayon(string coins) => coins switch
    {
        "carres" => 4,
        "ronds" => 26,
        _ => 14,
    };
}
