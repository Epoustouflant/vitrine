using System.Runtime.InteropServices;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>
/// Le verre flouté de Windows derrière une fenêtre (repris de la barre de Spotlight, fil 556) :
/// flou acrylique par la politique d'accent de la composition, coins arrondis par Windows 11.
/// Le flou est fait par Windows (DWM), pas par l'app : rien ne tourne de notre côté.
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
    /// Met (ou retire) le flou acrylique derrière toute la fenêtre. La teinte vient du fond WPF de
    /// la fenêtre : celle du flou est presque transparente. Faux si Windows l'a refusé.
    /// </summary>
    public static bool Flouter(nint hwnd, bool flou)
    {
        var accent = new Accent
        {
            Etat = flou ? 4 /* ACCENT_ENABLE_ACRYLICBLURBEHIND */ : 0 /* ACCENT_DISABLED */,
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
}
