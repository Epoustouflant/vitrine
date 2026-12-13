using System.Runtime.InteropServices;

namespace Vitrine.Widgets.Spotlight;

/// <summary>Appels Win32 propres à Spotlight : flou derrière la barre, coins arrondis, placement.</summary>
internal static partial class NatifSpotlight
{
    private const uint SWP_NOSIZE = 0x1;
    private const uint SWP_NOZORDER = 0x4;
    private const uint SWP_NOACTIVATE = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct Accent
    {
        public int Etat;
        public int Drapeaux;
        public uint Couleur;
        public int Animation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DonneesComposition
    {
        public int Attribut;
        public nint Donnees;
        public int Taille;
    }

    [LibraryImport("user32.dll")]
    private static partial int SetWindowCompositionAttribute(nint hwnd, ref DonneesComposition donnees);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint hwnd, nint apres, int x, int y, int cx, int cy, uint options);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint hwnd, int attribut, ref int valeur, int taille);

    /// <summary>
    /// Flou acrylique de Windows derrière la fenêtre (le verre de la maquette). La teinte vient du
    /// fond de la fenêtre : celle du flou est presque transparente.
    /// </summary>
    public static void Flouter(nint hwnd)
    {
        var accent = new Accent { Etat = 4 /* ACCENT_ENABLE_ACRYLICBLURBEHIND */, Couleur = 0x01000000 };
        var taille = Marshal.SizeOf<Accent>();
        var pointeur = Marshal.AllocHGlobal(taille);
        try
        {
            Marshal.StructureToPtr(accent, pointeur, false);
            var donnees = new DonneesComposition { Attribut = 19 /* WCA_ACCENT_POLICY */, Donnees = pointeur, Taille = taille };
            SetWindowCompositionAttribute(hwnd, ref donnees);
        }
        finally
        {
            Marshal.FreeHGlobal(pointeur);
        }
    }

    /// <summary>
    /// Coins arrondis par Windows 11 (lissés, flou compris). Une découpe par SetWindowRgn laissait
    /// le flou acrylique déborder en carré aux coins.
    /// </summary>
    public static void Arrondir(nint hwnd)
    {
        var preference = 2; // DWMWCP_ROUND
        DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref preference, sizeof(int));
    }

    /// <summary>
    /// Rendu par le processeur : une fenêtre affichée quelques secondes n'a pas besoin des surfaces
    /// Direct3D que WPF réserve sinon (et garde) à la taille de la fenêtre.
    /// </summary>
    public static void RenduLogiciel(nint hwnd)
    {
        if (System.Windows.Interop.HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } cible)
            cible.RenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
    }

    /// <summary>Place la fenêtre en pixels physiques, sans l'activer.</summary>
    public static void Placer(nint hwnd, int x, int y, int largeur = 0, int hauteur = 0) =>
        SetWindowPos(hwnd, 0, x, y, largeur, hauteur,
            SWP_NOZORDER | SWP_NOACTIVATE | (largeur == 0 ? SWP_NOSIZE : 0));
}
