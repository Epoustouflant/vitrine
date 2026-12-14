using System.Security.Cryptography;
using System.Text;

namespace Vitrine;

/// <summary>
/// Chiffre les secrets des réglages (<see cref="Coeur.Modules.ReglageSecret"/>) par Windows (DPAPI,
/// pour l'utilisateur courant) : <c>reglages.json</c> ne les montre jamais en clair, et seul ce
/// compte Windows, sur ce PC, peut les relire.
/// </summary>
internal static class Secrets
{
    // Propre à Vitrine : un autre programme qui appellerait DPAPI sans elle ne le relit pas.
    private static readonly byte[] Entropie = Encoding.UTF8.GetBytes("Vitrine.secret.v1");

    public static string Chiffrer(string clair) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(clair.Trim()), Entropie, DataProtectionScope.CurrentUser));

    /// <summary>Le secret en clair ; vide s'il n'y en a pas ou s'il est illisible (autre compte, autre PC).</summary>
    public static string Dechiffrer(string chiffre)
    {
        if (string.IsNullOrWhiteSpace(chiffre)) return "";
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(chiffre), Entropie, DataProtectionScope.CurrentUser));
        }
        catch (Exception e) when (e is CryptographicException or FormatException)
        {
            return "";
        }
    }
}
