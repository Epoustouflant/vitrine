using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Vitrine;

/// <summary>
/// Base des fenêtres de widget (reprise de Témoin) : sans cadre, transparente, absente de la barre
/// des tâches et d'Alt+Tab, et qui ne prend jamais le focus, même cliquée. Une fenêtre qui doit
/// recevoir la frappe (la barre de Spotlight) passe <see cref="PrendLeFocus"/> à vrai.
///
/// Dans un XAML : <c>&lt;local:FenetreSansFocus x:Class="…"&gt;</c>.
/// </summary>
public class FenetreSansFocus : Window
{
    private nint _hwnd;
    private bool _traversante;
    private bool _devant;

    public FenetreSansFocus()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(_hwnd)?.AddHook(Recevoir);
            AppliquerStyle();
        };
    }

    /// <summary>À poser avant l'affichage : la fenêtre accepte alors le focus (saisie au clavier).</summary>
    public bool PrendLeFocus { get; init; }

    /// <summary>Les clics traversent la fenêtre vers ce qui est dessous.</summary>
    public bool Traversante
    {
        get => _traversante;
        set
        {
            _traversante = value;
            AppliquerStyle();
        }
    }

    /// <summary>Toujours devant les autres fenêtres, sans jamais les activer.</summary>
    public bool ToujoursDevant
    {
        get => _devant;
        set
        {
            _devant = value;
            if (_hwnd != 0) Natif.ToujoursDevant(_hwnd, value);
        }
    }

    private void AppliquerStyle()
    {
        if (_hwnd == 0) return;
        var styles = Natif.WS_EX_TOOLWINDOW | (PrendLeFocus ? 0 : Natif.WS_EX_NOACTIVATE);
        if (_traversante)
            Natif.ChangerStyle(_hwnd, styles | Natif.WS_EX_TRANSPARENT | Natif.WS_EX_LAYERED);
        else
            Natif.ChangerStyle(_hwnd, styles, Natif.WS_EX_TRANSPARENT);
        if (_devant) Natif.ToujoursDevant(_hwnd, true);
    }

    private nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        if (message == Natif.WM_MOUSEACTIVATE && !PrendLeFocus)
        {
            traite = true;
            return Natif.MA_NOACTIVATE;
        }
        return 0;
    }
}
