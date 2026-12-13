using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Spotlight;
using Path = System.Windows.Shapes.Path;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Spotlight posé sur le bureau : un champ « Rechercher » qui ouvre la barre d'un clic. Un widget
/// ne prend jamais le focus, d'où la barre plutôt qu'une frappe sur place ; la barre est la même
/// que celle d'Alt+Espace (<see cref="BarreSpotlight"/>), récents compris. Glissé, il se déplace
/// comme les autres widgets ; seul un clic sans mouvement ouvre la barre.
/// </summary>
public sealed class WidgetRecherche : WidgetPose
{
    /// <summary>Au-delà de ce déplacement (pixels), l'appui est un glisser, pas un clic (comme le socle).</summary>
    private const double Seuil = 4;

    public override string Id => "spotlight-bureau";
    public override string Nom => "Recherche";
    public override Size Taille => new(360, 64);

    /// <summary>La taille de la barre qu'il ouvre (la sienne, distincte de celle d'Alt+Espace).</summary>
    public override IReadOnlyList<Reglage> Reglages => ReglagesSpotlight.Tous;

    public override FrameworkElement CreerApercu() => Champ();

    protected override FrameworkElement CreerContenu(ContexteWidget contexte)
    {
        var (barre, jeton) = BarreSpotlight.Prendre(contexte);
        contexte.Garder(jeton);

        var champ = Champ();
        champ.Cursor = Cursors.Hand;
        champ.ToolTip = "Clic : rechercher";
        // La fenêtre du widget capture la souris dès l'appui (pour le glisser) : le clic se lit
        // donc sur elle, en comparant la place du curseur à l'appui et au relâché.
        champ.Loaded += (_, _) =>
        {
            if (Window.GetWindow(champ) is not { } fenetre || champ.Tag is not null) return;
            champ.Tag = fenetre;
            (double X, double Y)? appui = null;
            fenetre.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler((_, _) => appui = Natif.Curseur()), handledEventsToo: true);
            fenetre.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler((_, _) =>
            {
                if (appui is not { } a) return;
                appui = null;
                var (x, y) = Natif.Curseur();
                if (Math.Abs(x - a.X) < Seuil && Math.Abs(y - a.Y) < Seuil) barre.Ouvrir(contexte);
            }), handledEventsToo: true);
        };
        return champ;
    }

    /// <summary>Loupe et invite, comme la barre fermée.</summary>
    private static FrameworkElement Champ()
    {
        var loupe = new Path
        {
            Data = Geometry.Parse(WidgetSpotlight.Loupe),
            Stroke = Verre.Doux,
            StrokeThickness = 2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Width = 20,
            Height = 20,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(2, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        var invite = new TextBlock
        {
            Text = "Rechercher",
            FontSize = 18,
            Foreground = Verre.Doux,
            VerticalAlignment = VerticalAlignment.Center,
        };
        return new DockPanel
        {
            Background = Brushes.Transparent, // le clic compte sur toute la plaque
            LastChildFill = true,
            Children = { loupe, invite },
        };
    }
}
