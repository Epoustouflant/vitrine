using System.Runtime.InteropServices;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>Appels Win32 de l'étagère et du placement : écrans, DPI, curseur, position des fenêtres.</summary>
internal static unsafe partial class Natif
{
    public const int WM_DPICHANGED = 0x02E0;
    private const int VK_SHIFT = 0x10;
    private const uint SWP_NOZORDER = 0x4;
    private static readonly nint HWND_BOTTOM = 1;
    private const uint GW_HWNDNEXT = 2;
    private const long WS_EX_TOPMOST = 0x8;
    private const int GWLP_HWNDPARENT = -8;

    /// <summary>Message envoyé à toutes les fenêtres quand Explorer (re)démarre.</summary>
    public static readonly int WM_TASKBARCREATED = (int)RegisterWindowMessage("TaskbarCreated");

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
        public readonly Cadre Cadre => new(Left, Top, Right - Left, Bottom - Top);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        public fixed char szDevice[32];
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool EnumDisplayMonitors(nint hdc, nint clip, delegate* unmanaged<nint, nint, RECT*, nint, int> rappel, nint donnee);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetMonitorInfo(nint moniteur, MONITORINFOEX* info);

    [LibraryImport("shcore.dll")]
    public static partial int GetDpiForMonitor(nint moniteur, int type, out uint x, out uint y);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetCursorPos(out POINT point);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetWindowRect(nint hwnd, out RECT rect);

    [LibraryImport("user32.dll")]
    private static partial short GetKeyState(int touche);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowPos")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PoserFenetre(nint hwnd, nint apres, int x, int y, int cx, int cy, uint options);

    [LibraryImport("user32.dll")]
    private static partial nint GetTopWindow(nint hwnd);

    [LibraryImport("user32.dll")]
    private static partial nint GetWindow(nint hwnd, uint relation);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint hwnd);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string nom);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string? classe, string? titre);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowEx(nint parent, nint apres, string? classe, string? titre);

    public static (double X, double Y) Curseur() => GetCursorPos(out var p) ? (p.X, p.Y) : (0, 0);

    public static bool MajEnfoncee => (GetKeyState(VK_SHIFT) & 0x8000) != 0;

    public static Cadre CadreFenetre(nint hwnd) => GetWindowRect(hwnd, out var r) ? r.Cadre : default;

    /// <summary>
    /// Place la fenêtre à ce cadre (pixels physiques), sans l'activer ni changer son rang. Si elle
    /// change d'écran et d'échelle en route, WPF la redimensionne : on la replace alors une seconde fois.
    /// </summary>
    public static void Placer(nint hwnd, Cadre cadre, bool avecTaille)
    {
        var options = SWP_NOACTIVATE | SWP_NOZORDER | (avecTaille ? 0 : SWP_NOSIZE);
        var dpi = GetDpiForWindow(hwnd);
        Poser(hwnd, cadre, options);
        if (GetDpiForWindow(hwnd) != dpi) Poser(hwnd, cadre, options);
    }

    private static void Poser(nint hwnd, Cadre c, uint options) =>
        PoserFenetre(hwnd, 0, (int)Math.Round(c.X), (int)Math.Round(c.Y), (int)Math.Round(c.Largeur), (int)Math.Round(c.Hauteur), options);

    /// <summary>Tout au fond, sur le papier peint, sous les fenêtres ordinaires.</summary>
    public static void AuFond(nint hwnd) => PoserFenetre(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

    /// <summary>
    /// En tête des fenêtres du bureau (widgets rattachés à Progman), juste sous la plus basse des
    /// fenêtres ordinaires, sans l'activer. Jamais HWND_TOP : pour une fenêtre possédée par le bureau,
    /// Windows remonte alors tout le bureau, widgets compris, par-dessus les fenêtres et les jeux.
    /// </summary>
    public static void AuDessusDuBureau(nint hwnd)
    {
        // Aucune fenêtre ordinaire visible : rien à passer devant, la place prise à l'affichage suffit.
        var sous = RangBureau.PlusBasseOrdinaire(Pile().Where(f => f.Hwnd != hwnd));
        if (sous != 0) PlacerSous(hwnd, sous);
    }

    /// <summary>Range la fenêtre juste sous <paramref name="sous"/>, sans l'activer ni la déplacer.</summary>
    public static void PlacerSous(nint hwnd, nint sous) =>
        PoserFenetre(hwnd, sous, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

    /// <summary>
    /// Les fenêtres visibles de la plus haute à la plus basse, jusqu'au bureau compris ; sans les
    /// fenêtres réduites ni celles « toujours devant ».
    /// </summary>
    public static List<FenetreEmpilee> Pile()
    {
        var progman = FindWindow("Progman", null);
        // Selon la version de Windows, les icônes du bureau sont dans Progman ou dans un WorkerW.
        nint worker = 0;
        while ((worker = FindWindowEx(0, worker, "WorkerW", null)) != 0)
            if (FindWindowEx(worker, 0, "SHELLDLL_DefView", null) != 0) break;
        var pile = new List<FenetreEmpilee>();
        for (var w = GetTopWindow(0); w != 0; w = GetWindow(w, GW_HWNDNEXT))
        {
            if (w == progman || (w == worker && IsWindowVisible(w)))
            {
                pile.Add(new(w, GenreFenetre.Bureau));
                break;
            }
            if (!IsWindowVisible(w) || IsIconic(w)) continue;
            if ((GetWindowLongPtr(w, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0) continue;
            var widget = progman != 0 && GetWindowLongPtr(w, GWLP_HWNDPARENT) == progman;
            pile.Add(new(w, widget ? GenreFenetre.Widget : GenreFenetre.Ordinaire));
        }
        return pile;
    }

    /// <summary>
    /// Donne le bureau (Progman, d'Explorer) pour propriétaire à la fenêtre : une fenêtre possédée
    /// reste au-dessus de son propriétaire, donc visible quand Win+D fait passer le bureau devant.
    /// Si Explorer meurt, Windows retire seulement le lien (fenêtre d'un autre processus) : on le
    /// refait à <see cref="WM_TASKBARCREATED"/>. Faux si le bureau est introuvable.
    /// </summary>
    public static bool SurLeBureau(nint hwnd)
    {
        var bureau = FindWindow("Progman", null);
        if (bureau == 0) return false;
        if (GetWindowLongPtr(hwnd, GWLP_HWNDPARENT) != bureau) SetWindowLongPtr(hwnd, GWLP_HWNDPARENT, bureau);
        return true;
    }

}
