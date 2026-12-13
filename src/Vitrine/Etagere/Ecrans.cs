using System.Runtime.InteropServices;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>Les écrans branchés, lus auprès de Windows à la demande (rien n'est tenu à jour en fond).</summary>
internal static unsafe class Ecrans
{
    public static IReadOnlyList<Ecran> Lire()
    {
        var liste = new List<Ecran>();
        var poignee = GCHandle.Alloc(liste);
        try
        {
            Natif.EnumDisplayMonitors(0, 0, &Rappel, GCHandle.ToIntPtr(poignee));
        }
        finally
        {
            poignee.Free();
        }
        return liste;
    }

    /// <summary>L'écran sous le curseur.</summary>
    public static Ecran SousCurseur(IReadOnlyList<Ecran> ecrans)
    {
        var (x, y) = Natif.Curseur();
        return Disposition.EcranDe(new Cadre(x, y, 1, 1), ecrans);
    }

    [UnmanagedCallersOnly]
    private static int Rappel(nint moniteur, nint hdc, Natif.RECT* rect, nint donnee)
    {
        var liste = (List<Ecran>)GCHandle.FromIntPtr(donnee).Target!;
        var info = new Natif.MONITORINFOEX { cbSize = sizeof(Natif.MONITORINFOEX) };
        if (!Natif.GetMonitorInfo(moniteur, &info)) return 1;
        var echelle = Natif.GetDpiForMonitor(moniteur, 0, out var dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1;
        liste.Add(new Ecran(new string(info.szDevice), info.rcMonitor.Cadre, info.rcWork.Cadre, echelle,
            Principal: (info.dwFlags & 1) != 0));
        return 1;
    }
}
