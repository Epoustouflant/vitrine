using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// Ce que l'Explorateur sait d'un fichier du Bureau : son nom affiché, son icône
/// (IShellItemImageFactory) et son menu du clic droit (IContextMenu). Les deux premiers se lisent
/// sur n'importe quel fil STA ; le menu, sur le fil de l'interface.
/// </summary>
internal static unsafe partial class Shell
{
    private static readonly Guid IidShellItem = new("43826d1e-e718-42ee-bc55-a1e261c37bfe");
    private static readonly Guid IidFabrique = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
    private static readonly Guid IidContextMenu = new("000214e4-0000-0000-c000-000000000046");
    private static readonly Guid BhidSfuiObject = new("3981e225-f559-11d3-8e3a-00c04f6837d5");
    private static readonly StrategyBasedComWrappers Enveloppes = new();

    /// <summary>Nom et icône (null si l'Explorateur n'en a pas) ; <paramref name="taille"/> en pixels.</summary>
    public static (string? Nom, BitmapSource? Icone) Lire(string chemin, int taille)
    {
        if (SHCreateItemFromParsingName(chemin, 0, IidShellItem, out var item) != 0 || item is null) return (null, null);
        string? nom = null;
        if (item.GetDisplayName(0 /* SIGDN_NORMALDISPLAY */, out var texte) == 0 && texte != 0)
        {
            nom = Marshal.PtrToStringUni(texte);
            Marshal.FreeCoTaskMem(texte);
        }
        BitmapSource? icone = null;
        if (item is IShellItemImageFactory fabrique
            && fabrique.GetImage(new Taille(taille, taille), 0x4 /* SIIGBF_ICONONLY */, out var hbitmap) == 0 && hbitmap != 0)
        {
            try
            {
                icone = Convertir(hbitmap);
            }
            finally
            {
                DeleteObject(hbitmap);
            }
        }
        return (nom, icone);
    }

    /// <summary>
    /// Le bitmap 32 bits de l'Explorateur en image WPF. Certains (exe sans couche alpha) arrivent de
    /// bas en haut (hauteur du DIB positive) et sans alpha du tout : on les remet à l'endroit, opaques.
    /// </summary>
    private static BitmapSource? Convertir(nint hbitmap)
    {
        DIBSECTION ds;
        if (GetObject(hbitmap, sizeof(DIBSECTION), &ds) != sizeof(DIBSECTION) || ds.dsBm.bmBits == 0 || ds.dsBm.bmBitsPixel != 32)
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(hbitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        var largeur = ds.dsBm.bmWidth;
        var hauteur = Math.Abs(ds.dsBm.bmHeight);
        var pas = ds.dsBm.bmWidthBytes;
        var pixels = new byte[pas * hauteur];
        var basEnHaut = ds.dsBmih.biHeight > 0;
        for (var y = 0; y < hauteur; y++)
        {
            var ligne = basEnHaut ? hauteur - 1 - y : y;
            Marshal.Copy(ds.dsBm.bmBits + ligne * pas, pixels, y * pas, pas);
        }
        var alpha = false;
        for (var i = 3; i < pixels.Length && !alpha; i += 4) alpha = pixels[i] != 0;
        if (!alpha)
            for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 0xFF;
        var image = BitmapSource.Create(largeur, hauteur, 96, 96, PixelFormats.Pbgra32, null, pixels, pas);
        image.Freeze();
        return image;
    }

    /// <summary>Le menu du clic droit de l'Explorateur pour ce fichier ; null s'il n'en a pas.</summary>
    public static IContextMenu? Menu(string chemin)
    {
        if (SHCreateItemFromParsingName(chemin, 0, IidShellItem, out var item) != 0 || item is null) return null;
        if (item.BindToHandler(0, BhidSfuiObject, IidContextMenu, out var brut) != 0 || brut == 0) return null;
        try
        {
            return (IContextMenu)Enveloppes.GetOrCreateObjectForComInstance(brut, CreateObjectFlags.None);
        }
        finally
        {
            Marshal.Release(brut);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Taille(int largeur, int hauteur)
    {
        public int Largeur = largeur;
        public int Hauteur = hauteur;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAP
    {
        public int bmType, bmWidth, bmHeight, bmWidthBytes;
        public short bmPlanes, bmBitsPixel;
        public nint bmBits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight;
        public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DIBSECTION
    {
        public BITMAP dsBm;
        public BITMAPINFOHEADER dsBmih;
        public fixed uint dsBitfields[3];
        public nint dshSection;
        public uint dsOffset;
    }

    [GeneratedComInterface]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    internal partial interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(nint contexte, in Guid bhid, in Guid iid, out nint objet);

        [PreserveSig]
        int GetParent(out nint parent);

        [PreserveSig]
        int GetDisplayName(int sigdn, out nint nom);

        [PreserveSig]
        int GetAttributes(uint masque, out uint attributs);

        [PreserveSig]
        int Compare(nint autre, uint mode, out int ordre);
    }

    [GeneratedComInterface]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    internal partial interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(Taille taille, int drapeaux, out nint hbitmap);
    }

    [GeneratedComInterface]
    [Guid("000214e4-0000-0000-c000-000000000046")]
    internal partial interface IContextMenu
    {
        [PreserveSig]
        int QueryContextMenu(nint hmenu, uint index, uint premier, uint dernier, uint drapeaux);

        [PreserveSig]
        int InvokeCommand(nint info);

        [PreserveSig]
        int GetCommandString(nuint commande, uint type, nint reserve, nint texte, uint taille);
    }

    [GeneratedComInterface]
    [Guid("000214f4-0000-0000-c000-000000000046")]
    internal partial interface IContextMenu2 : IContextMenu
    {
        [PreserveSig]
        int HandleMenuMsg(uint message, nint wParam, nint lParam);
    }

    [GeneratedComInterface]
    [Guid("bcfce0a0-ec17-11d0-8d10-00a0c90f2719")]
    internal partial interface IContextMenu3 : IContextMenu2
    {
        [PreserveSig]
        int HandleMenuMsg2(uint message, nint wParam, nint lParam, out nint resultat);
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHCreateItemFromParsingName(string chemin, nint contexte, in Guid iid,
        [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IShellItem>))] out IShellItem? item);

    [LibraryImport("gdi32.dll", EntryPoint = "GetObjectW")]
    private static partial int GetObject(nint objet, int taille, void* tampon);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint objet);
}
