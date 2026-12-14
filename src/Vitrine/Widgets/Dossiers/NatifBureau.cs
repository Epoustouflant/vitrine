using System.Runtime.InteropServices;
using Vitrine.Coeur.Dossiers;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// Le réglage « Afficher les icônes du bureau » de l'Explorateur : la liste des icônes est une
/// fenêtre SysListView32 dans SHELLDLL_DefView (sous Progman, ou sous un WorkerW selon la version
/// de Windows). L'Explorateur retient lui-même ce réglage d'une session à l'autre.
/// </summary>
internal sealed partial class IconesExplorateur : IIconesBureau
{
    private const uint WM_COMMAND = 0x0111;
    private const nint BasculerIcones = 0x7402; // commande « Afficher les icônes du bureau » de DefView
    private const uint SMTO_ABORTIFHUNG = 0x2;

    public bool Visibles
    {
        get
        {
            var vue = VueDuBureau();
            if (vue == 0) return true; // pas de bureau (Explorateur arrêté) : rien à remettre
            var liste = FindWindowEx(vue, 0, "SysListView32", null);
            return liste != 0 && IsWindowVisible(liste);
        }
    }

    public bool Montrer(bool visibles)
    {
        if (Visibles == visibles) return true;
        var vue = VueDuBureau();
        if (vue == 0) return false;
        SendMessageTimeout(vue, WM_COMMAND, BasculerIcones, 0, SMTO_ABORTIFHUNG, 3000, out _);
        return Visibles == visibles;
    }

    /// <summary>SHELLDLL_DefView du bureau, ou 0.</summary>
    private static nint VueDuBureau()
    {
        var progman = FindWindow("Progman", null);
        var vue = progman == 0 ? 0 : FindWindowEx(progman, 0, "SHELLDLL_DefView", null);
        var worker = (nint)0;
        while (vue == 0 && (worker = FindWindowEx(0, worker, "WorkerW", null)) != 0)
            vue = FindWindowEx(worker, 0, "SHELLDLL_DefView", null);
        return vue;
    }

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string? classe, string? titre);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowEx(nint parent, nint apres, string? classe, string? titre);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint hwnd);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    private static partial nint SendMessageTimeout(nint hwnd, uint message, nint wParam, nint lParam, uint options, uint delai, out nint resultat);
}
