using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>
/// Le fond d'écran flouté derrière une plaque de widget : un vrai flou gaussien, réglable, sans le
/// voile laiteux du flou acrylique de Windows. Calculé une fois par l'app (au placement, au
/// déplacement, au changement de fond), puis figé en image : rien ne tourne au repos. Les widgets
/// sont posés sur le bureau : ce qui est derrière eux, c'est le fond d'écran.
/// </summary>
internal static class FondFlou
{
    private static Infos? _infos;
    private static (string Chemin, int Largeur, int Hauteur, BitmapSource Image)? _image;
    private static DispatcherTimer? _oubli;

    static FondFlou() => SystemEvents.UserPreferenceChanged += (_, e) =>
    {
        if (e.Category != UserPreferenceCategory.Desktop) return;
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            _infos = null;
            _dimensions = ("", (0, 0));
            _image = null;
            Change?.Invoke();
        });
    };

    /// <summary>Le fond d'écran (ou sa disposition) a changé : les plaques sont à refaire.</summary>
    public static event Action? Change;

    /// <summary>
    /// Le morceau de fond d'écran derrière <paramref name="zone"/> (pixels physiques), flouté de
    /// <paramref name="rayon"/> px, à 96 ppp (un pixel d'image par pixel d'écran) ; null si le fond
    /// ne se lit pas (diaporama, fichier disparu).
    /// </summary>
    public static BitmapSource? Rendre(Cadre zone, double rayon)
    {
        try
        {
            var infos = _infos ??= Infos.Lire();
            var ecran = infos.EcranDe(zone);
            if (ecran is null || zone.Largeur < 1 || zone.Hauteur < 1) return null;
            if (ecran.Chemin != "" && !File.Exists(ecran.Chemin)) return null;

            var marge = (int)Math.Ceiling(rayon);
            var (l, h) = ((int)Math.Round(zone.Largeur), (int)Math.Round(zone.Hauteur));
            var (x0, y0) = (zone.X - marge, zone.Y - marge);
            var dessin = new DrawingVisual();
            using (var dc = dessin.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(infos.Couleur), null, new Rect(0, 0, l + 2 * marge, h + 2 * marge));
                if (ecran.Chemin != "")
                {
                    var (largeur, hauteur) = Dimensions(ecran.Chemin);
                    var pose = FondEcran.Pose(infos.Position, largeur, hauteur, ecran.Zone, infos.Bureau);
                    // Décodée à la taille où Windows l'affiche, pas plus : une photo de 20 Mpx
                    // pèserait 80 Mo en mémoire.
                    var image = Charger(ecran.Chemin, (int)Math.Min(largeur, Math.Ceiling(pose.Largeur)),
                        (int)Math.Min(hauteur, Math.Ceiling(pose.Hauteur)));
                    dc.PushClip(new RectangleGeometry(new Rect(ecran.Zone.X - x0, ecran.Zone.Y - y0, ecran.Zone.Largeur, ecran.Zone.Hauteur)));
                    foreach (var carreau in Carreaux(infos.Position, pose, ecran.Zone, zone, marge))
                        dc.DrawImage(image, new Rect(carreau.X - x0, carreau.Y - y0, carreau.Largeur, carreau.Hauteur));
                    dc.Pop();
                }
            }
            return Flouter(dessin, l, h, marge, rayon);
        }
        catch (Exception e) when (e is COMException or IOException or NotSupportedException or UnauthorizedAccessException
                                      or InvalidOperationException or ArgumentException or FileFormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Ce qui est à l'écran autour de <paramref name="zone"/> (pixels physiques), avec
    /// <paramref name="marge"/> px de plus de chaque côté pour le flou : fenêtres, voile, bureau,
    /// sauf les fenêtres exclues de la capture (<see cref="NatifVerre.ExclureDeLaCapture"/>). Pour un
    /// verre posé devant les fenêtres (l'étagère), que le fond d'écran seul ne suffit pas à rendre.
    /// Null si l'écran ne se lit pas.
    /// </summary>
    public static BitmapSource? Capturer(Cadre zone, int marge)
    {
        var (x, y) = ((int)Math.Round(zone.X) - marge, (int)Math.Round(zone.Y) - marge);
        var (l, h) = ((int)Math.Round(zone.Largeur) + 2 * marge, (int)Math.Round(zone.Hauteur) + 2 * marge);
        if (l < 1 || h < 1) return null;
        try
        {
            var image = NatifVerre.CapturerEcran(x, y, l, h);
            image?.Freeze();
            return image;
        }
        catch (Exception e) when (e is COMException or ArgumentException or InvalidOperationException or OutOfMemoryException)
        {
            return null;
        }
    }

    /// <summary>
    /// Floute une capture faite par <see cref="Capturer"/> avec la même <paramref name="marge"/> :
    /// le morceau de la zone seule, flouté de <paramref name="rayon"/> px (au plus la marge).
    /// </summary>
    public static BitmapSource Flouter(BitmapSource capture, int marge, double rayon)
    {
        var (l, h) = (capture.PixelWidth - 2 * marge, capture.PixelHeight - 2 * marge);
        var dessin = new DrawingVisual();
        using (var dc = dessin.RenderOpen())
            dc.DrawImage(capture, new Rect(0, 0, capture.PixelWidth, capture.PixelHeight));
        return Flouter(dessin, l, h, marge, Math.Min(rayon, marge));
    }

    /// <summary>
    /// Le flou gaussien d'un dessin de (l + 2 marge) × (h + 2 marge) px, découpé au milieu (l × h) :
    /// la marge donne au flou ce qui déborde de la zone, sans bord sombre.
    /// </summary>
    private static BitmapSource Flouter(Visual dessin, int l, int h, int marge, double rayon)
    {
        var racine = new ContainerVisual();
        racine.Children.Add(dessin);
        if (rayon > 0) racine.Effect = new BlurEffect { Radius = rayon, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality };
        var rendu = new RenderTargetBitmap(l + 2 * marge, h + 2 * marge, 96, 96, PixelFormats.Pbgra32);
        rendu.Render(racine);
        var morceau = new CroppedBitmap(rendu, new Int32Rect(marge, marge, l, h));
        // Copie à la taille du morceau seul : le grand rendu, marges comprises, est libéré.
        var fige = new WriteableBitmap(morceau);
        fige.Freeze();
        return fige;
    }

    /// <summary>Les places de l'image à dessiner : une seule, sauf en mosaïque.</summary>
    private static IEnumerable<Cadre> Carreaux(PositionFond position, Cadre pose, Cadre ecran, Cadre zone, int marge)
    {
        if (position != PositionFond.Mosaique)
        {
            yield return pose;
            yield break;
        }
        var premiereColonne = Math.Max(0, (int)Math.Floor((zone.X - marge - ecran.X) / pose.Largeur));
        var premiereLigne = Math.Max(0, (int)Math.Floor((zone.Y - marge - ecran.Y) / pose.Hauteur));
        for (var y = ecran.Y + premiereLigne * pose.Hauteur; y < zone.Y + zone.Hauteur + marge; y += pose.Hauteur)
        for (var x = ecran.X + premiereColonne * pose.Largeur; x < zone.X + zone.Largeur + marge; x += pose.Largeur)
            yield return new Cadre(x, y, pose.Largeur, pose.Hauteur);
    }

    /// <summary>La taille de l'image en pixels, lue dans son en-tête sans la décoder.</summary>
    private static (int Largeur, int Hauteur) Dimensions(string chemin)
    {
        if (_dimensions.Chemin == chemin) return _dimensions.Taille;
        using var flux = File.OpenRead(chemin);
        var image = BitmapDecoder.Create(flux, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile,
            BitmapCacheOption.None).Frames[0];
        _dimensions = (chemin, (image.PixelWidth, image.PixelHeight));
        return _dimensions.Taille;
    }

    private static (string Chemin, (int, int) Taille) _dimensions = ("", (0, 0));

    /// <summary>
    /// L'image du fond à la taille voulue, gardée quelques secondes (un glisser la redemande à
    /// chaque pas), puis oubliée.
    /// </summary>
    private static BitmapSource Charger(string chemin, int largeur, int hauteur)
    {
        if (_image is { } garde && garde.Chemin == chemin && garde.Largeur == largeur && garde.Hauteur == hauteur)
            return Retenir(garde.Image);
        _image = null;
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri(chemin);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        image.DecodePixelWidth = largeur;
        image.DecodePixelHeight = hauteur;
        image.EndInit();
        image.Freeze();
        _image = (chemin, largeur, hauteur, image);
        return Retenir(image);
    }

    private static BitmapSource Retenir(BitmapSource image)
    {
        if (_oubli is null)
        {
            _oubli = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
            _oubli.Tick += (_, _) =>
            {
                _oubli.Stop();
                _image = null;
            };
        }
        _oubli.Stop();
        _oubli.Start();
        return image;
    }

    private sealed record EcranFond(Cadre Zone, string Chemin);

    /// <summary>Ce que Windows dit du fond d'écran : disposition, couleur, image de chaque écran.</summary>
    private sealed record Infos(PositionFond Position, Color Couleur, IReadOnlyList<EcranFond> Ecrans)
    {
        public Cadre Bureau
        {
            get
            {
                var x = Ecrans.Min(e => e.Zone.X);
                var y = Ecrans.Min(e => e.Zone.Y);
                return new Cadre(x, y, Ecrans.Max(e => e.Zone.X + e.Zone.Largeur) - x, Ecrans.Max(e => e.Zone.Y + e.Zone.Hauteur) - y);
            }
        }

        /// <summary>L'écran où est le centre de la zone, à défaut le premier qu'elle touche.</summary>
        public EcranFond? EcranDe(Cadre zone)
        {
            var (cx, cy) = (zone.X + zone.Largeur / 2, zone.Y + zone.Hauteur / 2);
            return Ecrans.FirstOrDefault(e => e.Zone.Contient(cx, cy))
                ?? Ecrans.FirstOrDefault(e => zone.X < e.Zone.X + e.Zone.Largeur && e.Zone.X < zone.X + zone.Largeur
                                              && zone.Y < e.Zone.Y + e.Zone.Hauteur && e.Zone.Y < zone.Y + zone.Hauteur);
        }

        public static Infos Lire()
        {
            var fond = (IDesktopWallpaper)new DesktopWallpaper();
            try
            {
                var ecrans = new List<EcranFond>();
                for (uint i = 0; i < fond.GetMonitorDevicePathCount(); i++)
                {
                    var id = fond.GetMonitorDevicePathAt(i);
                    var r = fond.GetMonitorRECT(id);
                    if (r.Droite <= r.Gauche) continue; // écran débranché
                    ecrans.Add(new EcranFond(new Cadre(r.Gauche, r.Haut, r.Droite - r.Gauche, r.Bas - r.Haut), fond.GetWallpaper(id) ?? ""));
                }
                var c = fond.GetBackgroundColor(); // COLORREF : 0x00BBGGRR
                return new Infos((PositionFond)fond.GetPosition(), Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16)), ecrans);
            }
            finally
            {
                Marshal.ReleaseComObject(fond);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect32
    {
        public int Gauche, Haut, Droite, Bas;
    }

    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? ecran, [MarshalAs(UnmanagedType.LPWStr)] string chemin);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string? GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string ecran);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetMonitorDevicePathAt(uint index);

        uint GetMonitorDevicePathCount();

        Rect32 GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string ecran);

        void SetBackgroundColor(uint couleur);

        uint GetBackgroundColor();

        void SetPosition(int position);

        int GetPosition();
    }

    [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")]
    private class DesktopWallpaper { }
}
