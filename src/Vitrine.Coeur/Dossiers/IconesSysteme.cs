namespace Vitrine.Coeur.Dossiers;

/// <summary>
/// Les icônes du Bureau qui ne sont pas des fichiers (Corbeille, Ce PC…), désignées par leur nom
/// d'analyse de l'Explorateur (« ::{CLSID} »), qui sert de chemin partout ailleurs. Les dossiers
/// montrent celles que Windows montre : réglage « Icônes du bureau », clé
/// HideDesktopIcons\NewStartPanel (1 : masquée, 0 : montrée, absente : défaut de Windows).
/// </summary>
public static class IconesSysteme
{
    private sealed record Icone(string Clsid, string Nom, bool MontreeParDefaut);

    private static readonly Icone[] Toutes =
    [
        new("{645FF040-5081-101B-9F08-00AA002F954E}", "Corbeille", true),
        new("{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "Ce PC", false),
        new("{59031A47-3F72-44A7-89C5-5595FE6B30EE}", "Fichiers de l'utilisateur", false),
        new("{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", "Réseau", false),
        new("{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}", "Panneau de configuration", false),
    ];

    /// <summary>Les clés du registre à lire (CLSID entre accolades).</summary>
    public static IEnumerable<string> Clsids => Toutes.Select(i => i.Clsid);

    /// <summary>Les chemins des icônes montrées, d'après la valeur de masquage de chaque CLSID.</summary>
    public static IReadOnlyList<string> Montrees(Func<string, int?> masquage) =>
        Toutes.Where(i => masquage(i.Clsid) is { } v ? v == 0 : i.MontreeParDefaut)
            .Select(i => "::" + i.Clsid)
            .ToList();

    public static bool Est(string chemin) => chemin.StartsWith("::", StringComparison.Ordinal);

    /// <summary>Le nom de repli (l'Explorateur donne le sien, dans la langue de Windows).</summary>
    public static string? Nom(string chemin) =>
        Est(chemin) ? Toutes.FirstOrDefault(i => string.Equals("::" + i.Clsid, chemin, StringComparison.OrdinalIgnoreCase))?.Nom : null;
}
