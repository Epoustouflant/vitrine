using System.Windows.Media;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Le bureau s'assombrit légèrement sous la barre. Les clics le traversent : cliquer ailleurs
/// rend la main à la fenêtre visée, et la barre se ferme en perdant le focus.
/// </summary>
internal sealed class Voile : FenetreSansFocus
{
    public Voile()
    {
        Title = "Spotlight : voile";
        Background = new SolidColorBrush(Color.FromArgb(0x47, 0, 0, 0));
        Traversante = true;
        Topmost = true;
    }

    /// <summary>Couvre l'écran donné (pixels physiques).</summary>
    public void Couvrir(System.Drawing.Rectangle ecran)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        NatifSpotlight.Placer(hwnd, ecran.X, ecran.Y, ecran.Width, ecran.Height);
        Show();
        NatifSpotlight.Placer(hwnd, ecran.X, ecran.Y, ecran.Width, ecran.Height);
    }
}
