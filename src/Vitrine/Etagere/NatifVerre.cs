using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>Le flou que Windows met derrière une fenêtre (politique d'accent).</summary>
internal enum FlouWindows
{
    Aucun = 0, // ACCENT_DISABLED
    Simple = 3, // ACCENT_ENABLE_BLURBEHIND : flou seul, sans voile
    Acrylique = 4, // ACCENT_ENABLE_ACRYLICBLURBEHIND : flou, voile laiteux et grain
}

/// <summary>
/// Le verre flouté de Windows derrière une fenêtre (repris de la barre de Spotlight, fil 556) :
/// flou par la politique d'accent de la composition, coins arrondis par Windows 11. Le flou est
/// fait par Windows (DWM), pas par l'app : rien ne tourne de notre côté. Sa force ne se règle pas.
/// </summary>
internal static partial class NatifVerre
{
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

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint hwnd, int attribut, ref int valeur, int taille);

    /// <summary>
    /// Met (ou retire) le flou derrière toute la fenêtre. La teinte vient du fond WPF de la
    /// fenêtre : celle du flou est presque transparente. Faux si Windows l'a refusé.
    /// </summary>
    public static bool Flouter(nint hwnd, FlouWindows flou)
    {
        var accent = new Accent
        {
            Etat = (int)flou,
            Couleur = 0x01000000,
        };
        var taille = Marshal.SizeOf<Accent>();
        var pointeur = Marshal.AllocHGlobal(taille);
        try
        {
            Marshal.StructureToPtr(accent, pointeur, false);
            var donnees = new DonneesComposition { Attribut = 19 /* WCA_ACCENT_POLICY */, Donnees = pointeur, Taille = taille };
            return SetWindowCompositionAttribute(hwnd, ref donnees) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(pointeur);
        }
    }

    /// <summary>
    /// Coins arrondis par Windows 11, lissés, flou compris (sans effet avant Windows 11). Windows
    /// trace alors aussi un filet clair autour de la fenêtre, par-dessus le nôtre : il est retiré,
    /// pour que seule la bordure de la plaque (réglage « Bordure ») compte.
    /// </summary>
    public static void Arrondir(nint hwnd, CoinsWindows coins)
    {
        var preference = (int)coins;
        DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref preference, sizeof(int));
        var aucun = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
        DwmSetWindowAttribute(hwnd, 34 /* DWMWA_BORDER_COLOR */, ref aucun, sizeof(int));
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowDisplayAffinity(nint hwnd, uint affinite);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmFlush();

    [LibraryImport("user32.dll")]
    private static partial nint GetDC(nint hwnd);

    [LibraryImport("user32.dll")]
    private static partial int ReleaseDC(nint hwnd, nint dc);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleDC(nint dc);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleBitmap(nint dc, int largeur, int hauteur);

    [LibraryImport("gdi32.dll")]
    private static partial nint SelectObject(nint dc, nint objet);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(nint dest, int x, int y, int l, int h, nint source, int xs, int ys, uint operation);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint objet);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint dc);

    /// <summary>
    /// Exclut la fenêtre des captures d'écran (WDA_EXCLUDEFROMCAPTURE, Windows 10 2004 et après), ou
    /// l'y remet : l'étagère capture ce qui est derrière elle sans se voir, puis redevient visible
    /// aux captures (outil Capture, OBS). Faux si refusé.
    /// </summary>
    public static bool ExclureDeLaCapture(nint hwnd, bool exclure = true) => SetWindowDisplayAffinity(hwnd, exclure ? 0x11u : 0u);

    /// <summary>
    /// Un morceau de l'écran tel qu'affiché (pixels physiques), après la composition en cours
    /// (DwmFlush : une fenêtre qui vient d'apparaître y est). Null si Windows refuse.
    /// </summary>
    public static BitmapSource? CapturerEcran(int x, int y, int largeur, int hauteur)
    {
        DwmFlush();
        var ecran = GetDC(0);
        if (ecran == 0) return null;
        var dc = CreateCompatibleDC(ecran);
        var bitmap = CreateCompatibleBitmap(ecran, largeur, hauteur);
        try
        {
            var avant = SelectObject(dc, bitmap);
            const uint SRCCOPY = 0x00CC0020, CAPTUREBLT = 0x40000000;
            var lu = BitBlt(dc, 0, 0, largeur, hauteur, ecran, x, y, SRCCOPY | CAPTUREBLT);
            SelectObject(dc, avant);
            return lu ? Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, new Int32Rect(0, 0, largeur, hauteur),
                BitmapSizeOptions.FromEmptyOptions()) : null;
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(dc);
            ReleaseDC(0, ecran);
        }
    }
}
