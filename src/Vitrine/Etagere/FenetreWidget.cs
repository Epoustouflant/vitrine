using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>
/// La fenêtre d'un widget posé : une plaque de verre à la taille du widget, qui ne prend jamais le
/// focus. En mode placement, glissée au bouton gauche (au-delà de quelques pixels, pour laisser les
/// clics au contenu) ; menu au clic droit. Sert aussi d'aperçu pendant qu'on tire un widget de l'étagère.
/// </summary>
internal sealed class FenetreWidget : FenetreSansFocus
{
    private const double Seuil = 4;

    private readonly ScaleTransform _echelle = new(1, 1);
    private readonly Border _plaque;
    private (double X, double Y)? _appui;
    private bool _glisse;

    public FenetreWidget(WidgetPose widget, FrameworkElement contenu)
    {
        Widget = widget;
        Title = widget.Nom;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = Verre.Police;
        Foreground = Verre.Texte;
        UseLayoutRounding = true;
        Content = _plaque = Plaque(widget, contenu, _echelle);
        SourceInitialized += (_, _) => HwndSource.FromHwnd(Hwnd)?.AddHook(Recevoir);
    }

    public WidgetPose Widget { get; }

    /// <summary>Qui la place et la glisse ; null pour l'aperçu, que l'étagère pilote elle-même.</summary>
    public Etagere? Etagere { get; set; }

    public nint Hwnd => new WindowInteropHelper(this).EnsureHandle();

    public Cadre Cadre => Natif.CadreFenetre(Hwnd);

    public void ChoisirTaille(Taille taille) => _echelle.ScaleX = _echelle.ScaleY = PlacementWidget.Facteur(taille);

    /// <summary>
    /// Applique les réglages de plaque du widget : flou de Windows derrière la fenêtre (qui a
    /// exactement la taille de la plaque), coins, opacité, teinte, bordure.
    /// </summary>
    public void Habiller(Apparence apparence)
    {
        var flou = NatifVerre.Flouter(Hwnd, apparence.Flou) && apparence.Flou;
        NatifVerre.Arrondir(Hwnd, flou ? Coeur.Modules.Plaque.CoinsDeWindows(apparence.Coins) : CoinsWindows.Carres);
        (flou ? apparence : apparence.SansFlou()).Appliquer(_plaque, _echelle.ScaleX);
    }

    /// <summary>La plaque de verre d'un widget, à sa taille de base, contenu compris.</summary>
    public static Border Plaque(WidgetPose widget, FrameworkElement contenu, Transform? echelle = null)
    {
        var plaque = new Border
        {
            Width = widget.Taille.Width,
            Height = widget.Taille.Height,
            Background = Verre.Plaque,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16, 14, 16, 14),
            LayoutTransform = echelle ?? Transform.Identity,
            Child = contenu,
        };
        TextElement.SetFontFamily(plaque, Verre.Police);
        TextElement.SetForeground(plaque, Verre.Texte);
        return plaque;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        // On ne déplace un widget qu'en mode placement (étagère ouverte) : sinon le clic est au contenu.
        if (Etagere is not { Ouverte: true } || e.Handled) return;
        _appui = Natif.Curseur();
        CaptureMouse();
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_appui is not { } appui || Etagere is null) return;
        if (!_glisse)
        {
            var (x, y) = Natif.Curseur();
            if (Math.Abs(x - appui.X) < Seuil && Math.Abs(y - appui.Y) < Seuil) return;
            _glisse = true;
            var cadre = Cadre;
            Etagere.DebutGlisser(Widget, this, apercu: false,
                (appui.X - cadre.X) / cadre.Largeur, (appui.Y - cadre.Y) / cadre.Hauteur);
        }
        Etagere.Glisser();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        Lacher(annuler: false);
    }

    protected override void OnLostMouseCapture(System.Windows.Input.MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        Lacher(annuler: false);
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        if (e.Handled || Etagere is null || _glisse) return;
        e.Handled = true;
        Etagere.OuvrirMenu(this);
    }

    private void Lacher(bool annuler)
    {
        var glisse = _glisse;
        _appui = null;
        _glisse = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
        if (glisse) Etagere?.FinGlisser(annuler);
    }

    private nint Recevoir(nint hwnd, int message, nint wParam, nint lParam, ref bool traite)
    {
        // Échelle de l'écran changée (ou écran changé) : WPF redimensionne, puis on recale, sauf
        // pendant un glisser, que l'étagère mène elle-même.
        // Explorer redémarré : le lien au bureau est perdu, le recalage le refait.
        if ((message == Natif.WM_DPICHANGED || message == Natif.WM_TASKBARCREATED) && !_glisse && Etagere is { } etagere)
            Dispatcher.BeginInvoke(() => etagere.Recaler(Widget));
        return 0;
    }
}
