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

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string nom);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string? classe, string? titre);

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

    /// <summary>En tête des fenêtres ordinaires (pas « toujours devant »), sans l'activer.</summary>
    public static void AuDessus(nint hwnd) => PoserFenetre(hwnd, 0 /* HWND_TOP */, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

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
