namespace Vitrine.Coeur;

/// <summary>
/// Où Vitrine range ses fichiers : réglages et journal, dans un seul dossier. Sur le PC,
/// <c>%APPDATA%\Vitrine</c> ; en test, un dossier temporaire propre à chaque exécution.
/// </summary>
public sealed record Chemins(string Dossier)
{
    public string Reglages => Path.Combine(Dossier, "reglages.json");
    public string Journal => Path.Combine(Dossier, "vitrine.log");

    /// <summary>Le dossier de l'utilisateur Windows (<c>%APPDATA%\&lt;nom&gt;</c>).</summary>
    public static Chemins DansAppData(string nomDossier) =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), nomDossier));
}
