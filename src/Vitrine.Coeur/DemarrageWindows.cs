using System.Xml;
using System.Xml.Linq;

namespace Vitrine.Coeur;

/// <summary>Le Planificateur de tâches de Windows, pour l'utilisateur (implémenté dans l'app par schtasks).</summary>
public interface IPlanificateurTaches
{
    /// <summary>La définition XML de la tâche ; null si elle n'existe pas.</summary>
    string? LireXml(string nom);

    /// <summary>Crée la tâche, ou la remplace.</summary>
    void Creer(string nom, string xml);

    void Supprimer(string nom);
}

/// <summary>L'ancienne inscription dans <c>HKCU\…\CurrentVersion\Run</c>, qu'on ne fait plus que retirer.</summary>
public interface ICleDemarrage
{
    string? Lire(string nom);
    void Supprimer(string nom);
}

/// <summary>
/// Démarrage avec Windows : une tâche planifiée « Vitrine » déclenchée à l'ouverture de session,
/// qui suit le réglage <see cref="ReglagesVitrine.DemarrerAvecWindows"/> et le chemin actuel de
/// l'exe (un exe déplacé est réinscrit au lancement suivant). Repris de deej.
///
/// Une tâche plutôt que la clé Run : Windows la lance dès l'ouverture de session, alors que
/// l'Explorateur lance les entrées Run plus tard, l'une après l'autre. Elle tourne avec le jeton
/// de l'utilisateur (ni mot de passe ni droits d'administrateur), en priorité normale (4 et non
/// 7, le défaut des tâches), sans limite de temps et sur batterie. L'ancienne valeur Run est retirée.
/// </summary>
public sealed class DemarrageWindows(IPlanificateurTaches taches, ICleDemarrage cleRun, string cheminExe,
    string sidUtilisateur, string nom = Lancement.Nom)
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    /// <summary>La commande que lance la tâche, telle que <see cref="CommandeDe"/> la lit.</summary>
    public string Commande => $"\"{cheminExe}\" {Lancement.ArgumentOuvertureSession}";

    public bool EstInscrit => CommandeDe(taches.LireXml(nom)) is not null;

    public void Appliquer(bool voulu)
    {
        if (cleRun.Lire(nom) is not null) cleRun.Supprimer(nom);
        var actuelle = CommandeDe(taches.LireXml(nom));
        if (voulu && !string.Equals(actuelle, Commande, StringComparison.OrdinalIgnoreCase))
            taches.Creer(nom, Xml());
        else if (!voulu && actuelle is not null)
            taches.Supprimer(nom);
    }

    /// <summary>La définition de la tâche, pour <c>schtasks /Create /XML</c>.</summary>
    public string Xml()
    {
        XElement E(string n, params object[] contenu) => new(Ns + n, contenu);
        // Chemin Windows, découpé à la main : les tests tournent aussi sous Linux.
        var dossier = cheminExe[..Math.Max(cheminExe.LastIndexOfAny(['\\', '/']), 0)];
        return new XDocument(
            E("Task", new XAttribute("version", "1.3"),
                E("RegistrationInfo", E("Description", "Lance Vitrine à l'ouverture de session")),
                E("Principals", E("Principal", new XAttribute("id", "Author"),
                    E("UserId", sidUtilisateur),
                    E("LogonType", "InteractiveToken"),
                    E("RunLevel", "LeastPrivilege"))),
                E("Settings",
                    E("DisallowStartIfOnBatteries", "false"),
                    E("StopIfGoingOnBatteries", "false"),
                    E("ExecutionTimeLimit", "PT0S"),
                    E("MultipleInstancesPolicy", "IgnoreNew"),
                    E("Priority", "4"),
                    E("StartWhenAvailable", "true")),
                E("Triggers", E("LogonTrigger", E("UserId", sidUtilisateur))),
                E("Actions", new XAttribute("Context", "Author"),
                    E("Exec",
                        E("Command", cheminExe),
                        E("Arguments", Lancement.ArgumentOuvertureSession),
                        E("WorkingDirectory", dossier))))).ToString();
    }

    /// <summary>
    /// La commande de la première action d'une tâche (« "exe" arguments ») ; null si le texte n'est
    /// pas une tâche (message « introuvable » de schtasks).
    /// </summary>
    public static string? CommandeDe(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        try
        {
            var exec = XDocument.Parse(xml.Trim()).Descendants(Ns + "Exec").FirstOrDefault();
            var commande = exec?.Element(Ns + "Command")?.Value.Trim().Trim('"');
            if (string.IsNullOrEmpty(commande)) return null;
            var arguments = exec!.Element(Ns + "Arguments")?.Value.Trim();
            return string.IsNullOrEmpty(arguments) ? $"\"{commande}\"" : $"\"{commande}\" {arguments}";
        }
        catch (XmlException)
        {
            return null;
        }
    }
}
