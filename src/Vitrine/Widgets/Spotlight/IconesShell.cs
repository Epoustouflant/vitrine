using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Icônes des applis, demandées à l'Explorateur (IShellItemImageFactory) sur le fil de
/// l'interface, gardées en mémoire tant que le widget est allumé. Null si l'Explorateur n'en a pas.
/// </summary>
internal sealed partial class IconesShell
{
    private static readonly Guid IidFabrique = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
    private readonly Dictionary<string, ImageSource?> _cache = [];

    public ImageSource? Appli(string id, int taille)
    {
        if (_cache.TryGetValue(id, out var image)) return image;
        // Un emplacement (« shell:RecycleBinFolder ») se nomme tel quel ; une appli, dans le dossier des applis.
        image = Lire(id.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) ? id : $@"shell:AppsFolder\{id}", taille);
        _cache[id] = image;
        return image;
    }

    public void Vider() => _cache.Clear();

    private static ImageSource? Lire(string nomAnalyse, int taille)
    {
        if (SHCreateItemFromParsingName(nomAnalyse, 0, IidFabrique, out var fabrique) != 0 || fabrique is null) return null;
        // SIIGBF_ICONONLY (4) : l'icône, pas une vignette.
        if (fabrique.GetImage(new Taille(taille, taille), 0x4, out var hbitmap) != 0 || hbitmap == 0) return null;
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(hbitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception e) when (e is COMException or ArgumentException)
        {
            return null;
        }
        finally
        {
            DeleteObject(hbitmap);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Taille(int largeur, int hauteur)
    {
        public int Largeur = largeur;
        public int Hauteur = hauteur;
    }

    [GeneratedComInterface]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    internal partial interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(Taille taille, int drapeaux, out nint hbitmap);
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHCreateItemFromParsingName(string chemin, nint contexte, in Guid iid,
        [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IShellItemImageFactory>))] out IShellItemImageFactory? fabrique);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint objet);
}
