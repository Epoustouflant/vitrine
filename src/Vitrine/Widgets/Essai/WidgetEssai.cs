using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vitrine.Coeur.Modules;

namespace Vitrine.Widgets.Essai;

/// <summary>
/// Widget factice pour éprouver l'étagère et le placement : une carte fixe, rien ne tourne.
/// Montré seulement dans une copie d'essai (<c>--instance</c>).
/// </summary>
public sealed class WidgetEssai : WidgetPose
{
    public override string Id => "essai";
    public override string Nom => "Essai";
    public override bool EssaiSeulement => true;
    public override Size Taille => new(240, 128);

    public override FrameworkElement CreerApercu() => Carte();

    protected override FrameworkElement CreerContenu(ContexteWidget contexte) => Carte();

    private static FrameworkElement Carte()
    {
        var titre = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var etat = new TextBlock { Text = "32/32", FontSize = 13, Foreground = Verre.Ok };
        DockPanel.SetDock(etat, Dock.Right);
        titre.Children.Add(etat);
        titre.Children.Add(new TextBlock { Text = "Essai", FontSize = 13, FontWeight = FontWeights.Medium, Foreground = Verre.Doux });

        return new StackPanel
        {
            Children =
            {
                titre,
                Ligne("Processeur", "12 %"),
                Jauge(0.12),
                Ligne("Mémoire", "41 %"),
                Jauge(0.41),
            },
        };
    }

    private static DockPanel Ligne(string nom, string valeur)
    {
        var ligne = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var v = new TextBlock { Text = valeur, FontSize = 14 };
        DockPanel.SetDock(v, Dock.Right);
        ligne.Children.Add(v);
        ligne.Children.Add(new TextBlock { Text = nom, FontSize = 14, Foreground = Verre.Doux });
        return ligne;
    }

    private static Grid Jauge(double part)
    {
        var jauge = new Grid { Height = 3, Margin = new Thickness(0, 5, 0, 0) };
        jauge.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(part, GridUnitType.Star) });
        jauge.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - part, GridUnitType.Star) });
        var fond = new Border { CornerRadius = new CornerRadius(2), Background = Verre.Filet };
        Grid.SetColumnSpan(fond, 2);
        jauge.Children.Add(fond);
        jauge.Children.Add(new Border { CornerRadius = new CornerRadius(2), Background = Verre.Texte });
        return jauge;
    }
}
