using System.Diagnostics;
using System.Globalization;
using System.Text;
using Vitrine.Coeur;

namespace Vitrine;

/// <summary>
/// Le Planificateur de tâches par <c>schtasks.exe</c> (repris de deej) plutôt que par son API COM :
/// rien à maintenir en interop, et la création depuis un XML marche sans droits d'administrateur
/// pour une tâche de l'utilisateur. Pas <c>schtasks /Change</c>, qui demande le mot de passe.
/// Lent (un processus par appel) : appelé en fond, jamais sur le fil de l'interface.
/// </summary>
internal sealed class TachesSchtasks : IPlanificateurTaches
{
    public string? LireXml(string nom)
    {
        var (code, sortie) = Lancer($"/Query /TN \"{nom}\" /XML");
        return code == 0 ? sortie : null;
    }

    public void Creer(string nom, string xml)
    {
        var existe = LireXml(nom) is not null;
        var fichier = Path.Combine(Path.GetTempPath(), $"vitrine-tache-{Environment.ProcessId}.xml");
        try
        {
            // schtasks veut l'encodage que déclare le XML : UTF-16 avec sa marque.
            File.WriteAllText(fichier, "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" + xml, Encoding.Unicode);
            var (code, sortie) = Lancer($"/Create /TN \"{nom}\" /XML \"{fichier}\" /F");
            // Une tâche créée depuis une invite administrateur n'est que lisible par l'utilisateur.
            if (code != 0 && existe)
                throw new InvalidOperationException(
                    $"la tâche « {nom} » existante n'est pas modifiable sans droits d'administrateur ({sortie.Trim()}). "
                    + $"Supprime-la une fois depuis un terminal administrateur : schtasks /Delete /TN \"{nom}\" /F ; "
                    + "Vitrine la recrée au lancement suivant");
            Verifier(code, sortie, "créer", nom);
        }
        finally
        {
            File.Delete(fichier);
        }
    }

    public void Supprimer(string nom)
    {
        var (code, sortie) = Lancer($"/Delete /TN \"{nom}\" /F");
        Verifier(code, sortie, "supprimer", nom);
    }

    private static void Verifier(int code, string sortie, string action, string nom)
    {
        if (code != 0)
            throw new InvalidOperationException(
                $"impossible de {action} la tâche planifiée « {nom} » (schtasks : {code}) {sortie.Trim()}");
    }

    /// <summary>Lance schtasks ; la sortie est stdout, ou stderr s'il a échoué.</summary>
    private static (int Code, string Sortie) Lancer(string arguments)
    {
        // schtasks écrit dans la page de codes de la console (OEM) : « Accès refusé », pas « AccŠs refus‚ ».
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var oem = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        var infos = new ProcessStartInfo("schtasks.exe", arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = oem,
            StandardErrorEncoding = oem,
        };
        using var p = Process.Start(infos)!;
        var sortie = p.StandardOutput.ReadToEndAsync();
        var erreur = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(15_000))
        {
            try { p.Kill(); } catch (InvalidOperationException) { }
            return (-1, "délai dépassé");
        }
        return p.ExitCode == 0 ? (0, sortie.Result) : (p.ExitCode, erreur.Result);
    }
}
