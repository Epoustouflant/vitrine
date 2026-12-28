using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>
/// Garde les widgets du bureau sous les fenêtres. Rattachés au bureau (pour rester visibles après
/// Win+D), ils remontent avec lui quand Windows le ramène devant, au réveil du PC par exemple. On les
/// range alors sous la plus basse des fenêtres. Rien ne tourne au repos : on vérifie quand le rang
/// d'un widget change, et peu après un réveil, un déverrouillage ou un changement d'écrans.
/// </summary>
internal static class TenueAuFond
{
    private const int WM_WINDOWPOSCHANGED = 0x0047;
    private const uint SWP_NOZORDER = 0x4;

    /// <summary>Place du champ flags dans WINDOWPOS : deux poignées, puis quatre entiers.</summary>
    private static readonly int DecalageOptions = 2 * nint.Size + 4 * sizeof(int);

    private static readonly TimeSpan Calme = TimeSpan.FromMilliseconds(200);

    /// <summary>Au réveil, les écrans et les fenêtres reviennent en plusieurs secondes.</summary>
    private static readonly TimeSpan[] ApresReveil = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(10)];

    private static readonly Dictionary<nint, Func<bool>> Suivis = [];
    private static DispatcherTimer? _attente;
    private static DispatcherTimer? _reveil;
    private static int _passage;
    private static bool _range;

    /// <summary>
    /// Suit cette fenêtre jusqu'à sa fermeture. <paramref name="tenue"/> dit si elle doit être au
    /// fond en ce moment (faux pendant un glisser, ou « Toujours devant »).
    /// </summary>
    public static void Suivre(Window fenetre, nint hwnd, Func<bool> tenue)
    {
        if (Suivis.Count == 0) Abonner();
        Suivis[hwnd] = tenue;
        HwndSource.FromHwnd(hwnd)?.AddHook(Recevoir);
        fenetre.Closed += (_, _) =>
        {
            if (Suivis.Remove(hwnd) && Suivis.Count == 0) Desabonner();
        };
    }

    private static void Abonner()
    {
        _attente = new DispatcherTimer(DispatcherPriority.Background) { Interval = Calme };
        _attente.Tick += (_, _) =>
        {
            _attente?.Stop();
            Verifier("remontés par Windows");
        };
        _reveil = new DispatcherTimer(DispatcherPriority.Background);
        _reveil.Tick += (_, _) =>
        {
            Verifier("après réveil ou changement d'écrans");
            if (++_passage < ApresReveil.Length) _reveil!.Interval = ApresReveil[_passage] - ApresReveil[_passage - 1];
            else _reveil?.Stop();
        };
        SystemEvents.PowerModeChanged += Alimentation;
        SystemEvents.SessionSwitch += Session;
        SystemEvents.DisplaySettingsChanged += EcransChanges;
    }

    private static void Desabonner()
    {
        SystemEvents.PowerModeChanged -= Alimentation;
        SystemEvents.SessionSwitch -= Session;
        SystemEvents.DisplaySettingsChanged -= EcransChanges;
        _attente?.Stop();
        _reveil?.Stop();
        _attente = _reveil = null;
    }

    private static void Alimentation(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) Reveil("sortie de veille");
    }

    private static void Session(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionUnlock) Reveil("session déverrouillée");
    }

    private static void EcransChanges(object? sender, EventArgs e) => Reveil(null);

    private static void Reveil(string? note) => Application.Current?.Dispatcher.BeginInvoke(() =>
    {
        if (_reveil is null) return;
        if (note is not null) Journaliser(note);
        _passage = 0;
        _reveil.Stop();
        _reveil.Interval = ApresReveil[0];
        _reveil.Start();
    });

    private static nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        // Rang changé, et pas par nous : on laisse Windows finir (Win+D remonte tout en plusieurs pas).
        if (message == WM_WINDOWPOSCHANGED && !_range && _attente is not null
            && ((uint)Marshal.ReadInt32(lParam, DecalageOptions) & SWP_NOZORDER) == 0)
        {
            _attente.Stop();
            _attente.Start();
        }
        return 0;
    }

    private static void Verifier(string pourquoi)
    {
        var pile = Natif.Pile();
        var remontes = Suivis.Where(s => s.Value() && RangBureau.PasseDevant(s.Key, pile)).Select(s => s.Key).ToList();
        if (remontes.Count == 0) return;
        var sous = RangBureau.PlusBasseOrdinaire(pile);
        _range = true;
        try
        {
            foreach (var hwnd in remontes) Natif.PlacerSous(hwnd, sous);
        }
        finally
        {
            _range = false;
        }
        Journaliser($"{remontes.Count} widgets renvoyés sous les fenêtres ({pourquoi})");
    }

    private static void Journaliser(string texte) => ((App)Application.Current).Services.Journal.Ecrire("bureau", texte);
}
