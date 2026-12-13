using System.Windows.Interop;
using Vitrine.Coeur;

namespace Vitrine;

/// <summary>
/// Raccourcis clavier globaux (RegisterHotKey, repris de Témoin), tous reçus par une seule fenêtre
/// message invisible : aucune boucle, rien ne tourne entre deux appuis.
/// </summary>
internal sealed class Raccourcis : IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _actions = [];
    private int _prochainId = 1;

    public Raccourcis()
    {
        _source = new HwndSource(new HwndSourceParameters("Vitrine : raccourcis") { ParentWindow = new nint(-3), WindowStyle = 0 }); // HWND_MESSAGE
        _source.AddHook(Recevoir);
    }

    /// <summary>Inscrit le raccourci ; null s'il est déjà pris (par une autre app ou un autre widget).</summary>
    public IDisposable? Inscrire(Raccourci raccourci, Action action)
    {
        var id = _prochainId++;
        if (!Natif.RegisterHotKey(_source.Handle, id, (uint)raccourci.Modificateurs | Natif.MOD_NOREPEAT, raccourci.Touche))
            return null;
        _actions[id] = action;
        return new Inscription(this, id);
    }

    private void Desinscrire(int id)
    {
        if (_actions.Remove(id)) Natif.UnregisterHotKey(_source.Handle, id);
    }

    private nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        if (message == Natif.WM_HOTKEY && _actions.TryGetValue((int)wParam, out var action))
        {
            traite = true;
            action();
        }
        return 0;
    }

    public void Dispose()
    {
        foreach (var id in _actions.Keys.ToList()) Desinscrire(id);
        _source.Dispose();
    }

    private sealed class Inscription(Raccourcis raccourcis, int id) : IDisposable
    {
        public void Dispose() => raccourcis.Desinscrire(id);
    }
}
