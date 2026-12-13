using System.Text.RegularExpressions;

namespace Vitrine.Coeur;

/// <summary>
/// Ce que disent les arguments de la ligne de commande. <c>--instance &lt;nom&gt;</c> lance une copie
/// d'essai qui ne touche à rien de la vraie : son propre verrou, son propre dossier
/// (<c>%APPDATA%\Vitrine-&lt;nom&gt;</c>) et pas d'inscription au démarrage de Windows. Plusieurs fils
/// peuvent ainsi essayer leur exe sur le PC en même temps, sans modifier le code.
/// </summary>
public sealed partial record Lancement(string? Instance)
{
    public const string Nom = "Vitrine";

    public bool EstEssai => Instance is not null;
    public string NomDossier => Instance is null ? Nom : $"{Nom}-{Instance}";
    public string NomVerrou => $@"Local\{NomDossier}";

    /// <exception cref="ArgumentException">Argument inconnu ou nom d'instance invalide.</exception>
    public static Lancement Lire(IReadOnlyList<string> arguments)
    {
        string? instance = null;
        for (var i = 0; i < arguments.Count; i++)
        {
            if (arguments[i] != "--instance")
                throw new ArgumentException($"Argument inconnu : {arguments[i]}");
            if (i + 1 >= arguments.Count || !NomValide().IsMatch(arguments[i + 1]))
                throw new ArgumentException("--instance attend un nom de lettres, chiffres ou tirets");
            instance = arguments[++i];
        }
        return new Lancement(instance);
    }

    [GeneratedRegex("^[A-Za-z0-9-]{1,40}$")]
    private static partial Regex NomValide();
}
