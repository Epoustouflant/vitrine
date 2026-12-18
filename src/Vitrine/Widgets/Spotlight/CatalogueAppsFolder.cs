using System.Runtime.InteropServices;
using Vitrine.Coeur.Spotlight;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Les applis de <c>shell:AppsFolder</c> (menu Démarrer : bureau et Store), lues par l'objet
/// Shell.Application sur un fil STA à part, le temps de la lecture.
/// </summary>
internal sealed partial class CatalogueAppsFolder : ICatalogueApplis
{
    public IReadOnlyList<Appli> Lire()
    {
        IReadOnlyList<Appli> applis = [];
        Exception? erreur = null;
        var fil = new Thread(() =>
        {
            try
            {
                applis = LireSurSta();
            }
            catch (Exception e)
            {
                erreur = e;
            }
        }) { IsBackground = true, Name = "Spotlight : applis" };
        fil.SetApartmentState(ApartmentState.STA);
        fil.Start();
        fil.Join();
        if (erreur is not null) throw new InvalidOperationException("lecture de shell:AppsFolder", erreur);
        return applis;
    }

    private static List<Appli> LireSurSta()
    {
        var type = Type.GetTypeFromProgID("Shell.Application") ?? throw new InvalidOperationException("Shell.Application absent");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic dossier = shell.NameSpace("shell:AppsFolder");
            // Les emplacements de Windows d'abord : ils l'emportent sur une appli de même nom.
            var applis = new List<Appli>(EmplacementsWindows.Tous);
            foreach (var element in dossier.Items())
            {
                string nom = element.Name;
                string id = element.Path;
                if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(id)) continue;
                // Les liens vers des pages web ou des documents ne sont pas des applis.
                if (id.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
                applis.Add(new Appli(nom, id, Appli.CheminDepuisId(id, DossierConnu)));
            }
            return applis;
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }

    private static string? DossierConnu(Guid id)
    {
        if (SHGetKnownFolderPath(id, 0, 0, out var chemin) != 0) return null;
        try
        {
            return Marshal.PtrToStringUni(chemin);
        }
        finally
        {
            Marshal.FreeCoTaskMem(chemin);
        }
    }

    [LibraryImport("shell32.dll")]
    private static partial int SHGetKnownFolderPath(in Guid id, uint options, nint jeton, out nint chemin);
}
