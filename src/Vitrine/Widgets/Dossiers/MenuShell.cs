using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// Le menu du clic droit d'une icône : celui de l'Explorateur (ouvrir, ouvrir avec, propriétés…),
/// plus les lignes de Vitrine en bas. Le menu a pour propriétaire une fenêtre cachée à lui, hors
/// du bureau : la passer au premier plan ne remonte pas le bureau et ses widgets devant les fenêtres.
/// </summary>
internal static unsafe partial class MenuShell
{
    /// <summary>Une ligne de Vitrine ; <see cref="Sous"/> en fait un sous-menu.</summary>
    public sealed record Ligne(string Texte, Action? Action, IReadOnlyList<Ligne>? Sous = null);

    private const uint Premier = 1, Dernier = 0x7FFF, PremierAjout = 0x8000;
    private const uint MF_STRING = 0x0, MF_POPUP = 0x10, MF_SEPARATOR = 0x800, MF_GRAYED = 0x1;
    private const uint TPM_RIGHTBUTTON = 0x2, TPM_RETURNCMD = 0x100;
    private const int CMIC_MASK_UNICODE = 0x4000, CMIC_MASK_PTINVOKE = 0x20000000;

    private static Shell.IContextMenu2? _actif;

    /// <summary>Ouvre le menu à la souris (modal) et lance la ligne choisie.</summary>
    public static void Ouvrir(string chemin, IReadOnlyList<Ligne> lignes)
    {
        // Fenêtre cachée, sans propriétaire : elle reçoit les messages des sous-menus de l'Explorateur.
        using var source = new HwndSource(new HwndSourceParameters("Vitrine menu")
        {
            WindowStyle = unchecked((int)0x80000000), // WS_POPUP, jamais montrée
            ExtendedWindowStyle = 0x80, // WS_EX_TOOLWINDOW
            Width = 0,
            Height = 0,
        });
        source.AddHook(Recevoir);
        var proprietaire = source.Handle;
        var menu = CreatePopupMenu();
        var sousMenus = new List<nint>();
        try
        {
            var shell = Shell.Menu(chemin);
            shell?.QueryContextMenu(menu, 0, Premier, Dernier, 0 /* CMF_NORMAL */);
            var actions = new Dictionary<uint, Action>();
            var id = PremierAjout;
            if (lignes.Count > 0 && GetMenuItemCount(menu) > 0) AppendMenuW(menu, MF_SEPARATOR, 0, null);
            Ajouter(menu, lignes, actions, sousMenus, ref id);

            GetCursorPos(out var point);
            _actif = shell as Shell.IContextMenu2;
            // Sans fenêtre au premier plan, un menu ne se referme pas quand on clique ailleurs.
            SetForegroundWindow(proprietaire);
            var choix = (uint)TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, point.X, point.Y, proprietaire, 0);
            PostMessageW(proprietaire, 0 /* WM_NULL */, 0, 0);
            _actif = null;

            if (actions.TryGetValue(choix, out var action)) action();
            else if (shell is not null && choix >= Premier && choix <= Dernier) Invoquer(shell, choix - Premier, proprietaire, chemin, point);
        }
        finally
        {
            _actif = null;
            DestroyMenu(menu); // détruit aussi les sous-menus attachés
        }
    }

    private static void Ajouter(nint menu, IReadOnlyList<Ligne> lignes, Dictionary<uint, Action> actions, List<nint> sousMenus, ref uint id)
    {
        foreach (var ligne in lignes)
        {
            if (ligne.Sous is { } sous)
            {
                var sm = CreatePopupMenu();
                sousMenus.Add(sm);
                Ajouter(sm, sous, actions, sousMenus, ref id);
                AppendMenuW(menu, MF_POPUP | (sous.Count == 0 ? MF_GRAYED : 0), (nuint)sm, ligne.Texte);
                continue;
            }
            if (ligne.Action is { } a) actions[id] = a;
            AppendMenuW(menu, MF_STRING | (ligne.Action is null ? MF_GRAYED : 0), id++, ligne.Texte);
        }
    }

    private static void Invoquer(Shell.IContextMenu shell, uint verbe, nint proprietaire, string chemin, POINT point)
    {
        var dossier = Marshal.StringToHGlobalUni(Path.GetDirectoryName(chemin) ?? "");
        try
        {
            var info = new CMINVOKECOMMANDINFOEX
            {
                cbSize = sizeof(CMINVOKECOMMANDINFOEX),
                fMask = CMIC_MASK_UNICODE | CMIC_MASK_PTINVOKE,
                hwnd = proprietaire,
                lpVerb = (nint)verbe,
                lpVerbW = (nint)verbe,
                lpDirectoryW = dossier,
                nShow = 1, // SW_SHOWNORMAL
                ptInvoke = point,
            };
            shell.InvokeCommand((nint)(&info));
        }
        finally
        {
            Marshal.FreeHGlobal(dossier);
        }
    }

    private static nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        if (!Transmettre(message, wParam, lParam, out var resultat)) return 0;
        traite = true;
        return resultat;
    }

    /// <summary>
    /// Sous-menus « Ouvrir avec », « Envoyer vers »… remplis et dessinés par l'Explorateur pendant
    /// que le menu est ouvert.
    /// </summary>
    private static bool Transmettre(int message, nint wParam, nint lParam, out nint resultat)
    {
        resultat = 0;
        if (_actif is null || message is not (0x0117 or 0x002B or 0x002C or 0x0120)) return false; // INITMENUPOPUP, DRAWITEM, MEASUREITEM, MENUCHAR
        if (_actif is Shell.IContextMenu3 m3) return m3.HandleMenuMsg2((uint)message, wParam, lParam, out resultat) == 0;
        return _actif.HandleMenuMsg((uint)message, wParam, lParam) == 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CMINVOKECOMMANDINFOEX
    {
        public int cbSize, fMask;
        public nint hwnd, lpVerb, lpParameters, lpDirectory;
        public int nShow, dwHotKey;
        public nint hIcon, lpTitle, lpVerbW, lpParametersW, lpDirectoryW, lpTitleW;
        public POINT ptInvoke;
    }

    [LibraryImport("user32.dll")]
    private static partial nint CreatePopupMenu();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyMenu(nint menu);

    [LibraryImport("user32.dll")]
    private static partial int GetMenuItemCount(nint menu);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AppendMenuW(nint menu, uint drapeaux, nuint id, string? texte);

    [LibraryImport("user32.dll")]
    private static partial int TrackPopupMenuEx(nint menu, uint drapeaux, int x, int y, nint hwnd, nint parametres);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessageW(nint hwnd, uint message, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out POINT point);
}
