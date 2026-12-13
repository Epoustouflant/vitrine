using System.Text.Json;

namespace Vitrine.Coeur;

/// <summary>Exe d'une publication GitHub du dépôt : sa version, et de quoi le télécharger et le vérifier.</summary>
public sealed record VersionPubliee(Version Version, long IdFichier, long Taille, string? Sha256);

/// <summary>
/// Mise à jour de Vitrine par les publications GitHub du dépôt, que la CI crée à chaque push sur main
/// (tag v0.1.N, fichier Vitrine.exe). Repris de Témoin.
/// </summary>
public static class MiseAJour
{
    public const string NomExe = "Vitrine.exe";

    /// <summary>Version d'un exe sur trois chiffres (0.1.N), comme les tags de la CI.</summary>
    public static Version SurTroisChiffres(Version? version) =>
        version is null ? new Version(0, 0, 0) : new Version(version.Major, version.Minor, Math.Max(version.Build, 0));

    /// <summary>
    /// Met le nouvel exe à la place de celui qui tourne : Windows refuse d'écraser un exe en marche
    /// mais accepte de le renommer. L'ancien reste en .ancien jusqu'au lancement suivant.
    /// </summary>
    public static void Remplacer(string cheminExe, string cheminNouveau)
    {
        var ancien = cheminExe + ".ancien";
        File.Move(cheminExe, ancien, overwrite: true);
        try
        {
            File.Move(cheminNouveau, cheminExe);
        }
        catch
        {
            File.Move(ancien, cheminExe);
            throw;
        }
    }

    /// <summary>Au lancement : efface l'ancien exe et un téléchargement interrompu, s'il en reste.</summary>
    public static void Nettoyer(string cheminExe)
    {
        foreach (var reste in new[] { ".ancien", ".nouveau", ".nouveau.partiel" })
        {
            try { File.Delete(cheminExe + reste); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Lit la réponse de /releases/latest ; null si elle n'a pas d'exe ou de version lisible.</summary>
    public static VersionPubliee? Lire(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var racine = doc.RootElement;
            if (!racine.TryGetProperty("tag_name", out var tag) || tag.GetString() is not { } texte
                || !Version.TryParse(texte.TrimStart('v', 'V'), out var version)
                || !racine.TryGetProperty("assets", out var fichiers) || fichiers.ValueKind != JsonValueKind.Array)
            {
                return null;
            }
            foreach (var f in fichiers.EnumerateArray())
            {
                if (f.GetProperty("name").GetString() != NomExe) continue;
                string? sha = null;
                if (f.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String
                    && d.GetString() is { } digest && digest.StartsWith("sha256:", StringComparison.Ordinal))
                {
                    sha = digest["sha256:".Length..].ToLowerInvariant();
                }
                return new VersionPubliee(version, f.GetProperty("id").GetInt64(), f.GetProperty("size").GetInt64(), sha);
            }
            return null;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
