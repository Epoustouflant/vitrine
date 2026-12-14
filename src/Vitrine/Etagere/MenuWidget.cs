using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Documents;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using Vitrine.Coeur.Placement;

namespace Vitrine;

/// <summary>
/// Le menu d'un widget posé, au clic droit (maquette « reglage ») : trois tailles, « Toujours
/// devant », « Réglages » (les siens et sa plaque, voir <see cref="PanneauReglages"/>), « Ranger ». Petit verre, des icônes, aucun texte de plus.
/// </summary>
internal static class MenuWidget
{
    private const string IconeEpingle = "M12 17v5M5 17h14l-2-5V4H7v8z";
    internal const string IconeReglages = "M4 7h10M18 7h2M4 17h4M12 17h8M14 7a2 2 0 1 0 4 0a2 2 0 1 0 -4 0M8 17a2 2 0 1 0 4 0a2 2 0 1 0 -4 0";
    private const string IconeRanger = "M12 4v12M6 11l6 6 6-6M4 20h16";

    public static void Ouvrir(FenetreWidget fenetre, PlacementWidget placement,
        Action<Taille> taille, Action<bool> devant, Action? reglages, Action ranger)
    {
        var popup = new Popup
        {
            AllowsTransparency = true,
            StaysOpen = false,
            Placement = PlacementMode.MousePoint,
            PlacementTarget = fenetre,
        };
        void Puis(Action action)
        {
            popup.IsOpen = false;
            action();
        }

        var tailles = new UniformGrid { Columns = 3, Margin = new Thickness(4) };
        foreach (var (t, l, h, nom) in new[] { (Taille.Petit, 12, 9, "Petit"), (Taille.Moyen, 17, 12, "Moyen"), (Taille.Grand, 22, 15, "Grand") })
        {
            var choisie = placement.Taille == t;
            var bouton = new Border
            {
                Height = 30,
                Margin = new Thickness(2, 0, 2, 0),
                CornerRadius = new CornerRadius(7),
                Background = choisie ? Verre.Choisi : Brushes.Transparent,
                ToolTip = nom,
                Child = new Border
                {
                    Width = l,
                    Height = h,
                    BorderThickness = new Thickness(1.5),
                    CornerRadius = new CornerRadius(3),
                    BorderBrush = choisie ? Verre.Texte : Verre.Doux,
                },
            };
            Survol(bouton, choisie ? Verre.Choisi : Brushes.Transparent);
            bouton.MouseLeftButtonUp += (_, _) => Puis(() => taille(t));
            tailles.Children.Add(bouton);
        }

        var interrupteur = Interrupteur(placement.ToujoursDevant);
        var lignes = new StackPanel
        {
            Children =
            {
                tailles,
                Filet(),
                Ligne(IconeEpingle, "Toujours devant", interrupteur, () => Puis(() => devant(!placement.ToujoursDevant))),
            },
        };
        if (reglages is not null) lignes.Children.Add(Ligne(IconeReglages, "Réglages", null, () => Puis(reglages)));
        lignes.Children.Add(Ligne(IconeRanger, "Ranger", null, () => Puis(ranger)));
        Montrer(popup, lignes);
    }

    /// <summary>Un menu de même verre, fait de simples lignes (icône au trait, texte, action), à la souris.</summary>
    public static void OuvrirLignes(UIElement cible, IReadOnlyList<(string Icone, string Texte, Action Action)> lignes)
    {
        var popup = new Popup
        {
            AllowsTransparency = true,
            StaysOpen = false,
            Placement = PlacementMode.MousePoint,
            PlacementTarget = cible,
        };
        var pile = new StackPanel();
        foreach (var (icone, texte, action) in lignes)
            pile.Children.Add(Ligne(icone, texte, null, () =>
            {
                popup.IsOpen = false;
                action();
            }));
        Montrer(popup, pile);
    }

    private static void Montrer(Popup popup, UIElement lignes)
    {
        var racine = new Border
        {
            Margin = new Thickness(0, 0, 24, 24), // place pour l'ombre
            MinWidth = 186,
            Padding = new Thickness(6),
            CornerRadius = new CornerRadius(Verre.Rayon),
            Background = Verre.Menu,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            Effect = Verre.Ombre(30, 10, 0.4),
            Child = lignes,
        };
        TextElement.SetFontFamily(racine, Verre.Police);
        TextElement.SetFontSize(racine, 14);
        TextElement.SetForeground(racine, Verre.Texte);
        popup.Child = racine;
        // Le popup a sa propre fenêtre, créée à l'ouverture : on la floute alors (teinte du menu
        // de la maquette).
        popup.Opened += (_, _) =>
        {
            if (PresentationSource.FromVisual(racine) is System.Windows.Interop.HwndSource source)
                Verre.Flouter(source.Handle, racine, 0.55);
        };
        popup.IsOpen = true;
    }

    private static Border Ligne(string icone, string texte, UIElement? fin, Action action)
    {
        var grille = new DockPanel { LastChildFill = true };
        var trace = new Path
        {
            Data = Geometry.Parse(icone),
            Stroke = Verre.Texte,
            StrokeThickness = 2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Width = 16,
            Height = 16,
            Stretch = Stretch.Uniform,
            Opacity = 0.85,
            Margin = new Thickness(0, 0, 10, 0),
        };
        DockPanel.SetDock(trace, Dock.Left);
        grille.Children.Add(trace);
        if (fin is not null)
        {
            DockPanel.SetDock(fin, Dock.Right);
            grille.Children.Add(fin);
        }
        grille.Children.Add(new TextBlock { Text = texte, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        var ligne = new Border
        {
            Padding = new Thickness(10, 7, 10, 7),
            CornerRadius = new CornerRadius(7),
            Background = Brushes.Transparent,
            Child = grille,
        };
        Survol(ligne, Brushes.Transparent);
        ligne.MouseLeftButtonUp += (_, _) => action();
        return ligne;
    }

    internal static FrameworkElement Interrupteur(bool actif)
    {
        var fond = new Border
        {
            Width = 30,
            Height = 16,
            CornerRadius = new CornerRadius(8),
            Background = actif ? Verre.Ok : Verre.Filet,
            VerticalAlignment = VerticalAlignment.Center,
        };
        fond.Child = new Ellipse
        {
            Width = 12,
            Height = 12,
            Fill = actif ? new SolidColorBrush(Color.FromRgb(0x16, 0x18, 0x1E)) : Brushes.White,
            HorizontalAlignment = actif ? System.Windows.HorizontalAlignment.Right : System.Windows.HorizontalAlignment.Left,
            Margin = new Thickness(2, 0, 2, 0),
        };
        return fond;
    }

    private static Border Filet() => new()
    {
        Height = 1,
        Background = Verre.FiletLeger,
        Margin = new Thickness(4, 3, 4, 3),
    };

    private static void Survol(Border element, Brush repos)
    {
        element.MouseEnter += (_, _) => element.Background = Verre.Survol;
        element.MouseLeave += (_, _) => element.Background = repos;
    }
}
