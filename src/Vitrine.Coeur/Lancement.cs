using System.Text.RegularExpressions;

namespace Vitrine.Coeur;

/// <summary>
/// Ce que disent les arguments de la ligne de commande. <c>--instance &lt;nom&gt;</c> lance une copie
/// d'essai qui ne touche à rien de la vraie : son propre verrou, son propre dossier
/// (<c>%APPDATA%\Vitrine-&lt;nom&gt;</c>) et pas d'inscription au démarrage de Windows. Plusieurs fils
/// peuvent ainsi essayer leur exe sur le PC en même temps, sans modifier le code.
/// <c>--apres-mise-a-jour</c> : Vitrine relancée par sa mise à jour, qui attend que l'ancienne rende le verrou.
/// <c>--ouverture-session</c> : lancée par la tâche planifiée à l'ouverture de session (<see cref="DemarrageWindows"/>).
/// <c>--remettre-icones</c> (désinstallation) : remet les icônes du bureau masquées par Vitrine, et s'arrête.
/// </summary>
public sealed partial record Lancement(string? Instance, bool ApresMiseAJour = false, bool OuvertureSession = false,
    bool RemettreIcones = false)
{
    public const string Nom = "Vitrine";
    public const string ArgumentApresMiseAJour = "--apres-mise-a-jour";
    public const string ArgumentOuvertureSession = "--ouverture-session";
    public const string ArgumentRemettreIcones = "--remettre-icones";

    public bool EstEssai => Instance is not null;
    public string NomDossier => Instance is null ? Nom : $"{Nom}-{Instance}";
    public string NomVerrou => $@"Local\{NomDossier}";

    /// <summary>Arguments de la Vitrine relancée après une mise à jour : même instance.</summary>
    public IReadOnlyList<string> ArgumentsRelance =>
        Instance is null ? [ArgumentApresMiseAJour] : ["--instance", Instance, ArgumentApresMiseAJour];

    /// <exception cref="ArgumentException">Argument inconnu ou nom d'instance invalide.</exception>
    public static Lancement Lire(IReadOnlyList<string> arguments)
    {
        string? instance = null;
        var apresMiseAJour = false;
        var ouvertureSession = false;
        var remettreIcones = false;
        for (var i = 0; i < arguments.Count; i++)
        {
            if (arguments[i] == ArgumentOuvertureSession)
            {
                ouvertureSession = true;
                continue;
            }
            if (arguments[i] == ArgumentApresMiseAJour)
            {
                apresMiseAJour = true;
                continue;
            }
            if (arguments[i] == ArgumentRemettreIcones)
            {
                remettreIcones = true;
                continue;
            }
            if (arguments[i] != "--instance")
                throw new ArgumentException($"Argument inconnu : {arguments[i]}");
            if (i + 1 >= arguments.Count || !NomValide().IsMatch(arguments[i + 1]))
                throw new ArgumentException("--instance attend un nom de lettres, chiffres ou tirets");
            instance = arguments[++i];
        }
        return new Lancement(instance, apresMiseAJour, ouvertureSession, remettreIcones);
    }

    [GeneratedRegex("^[A-Za-z0-9-]{1,40}$")]
    private static partial Regex NomValide();
}
