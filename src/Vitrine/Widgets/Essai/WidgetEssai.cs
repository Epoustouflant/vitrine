using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vitrine.Coeur.Modules;

namespace Vitrine.Widgets.Essai;

/// <summary>
/// Widget factice pour éprouver l'étagère, le placement et le panneau de réglages : une carte
/// fixe, rien ne tourne. Montré seulement dans une copie d'essai (<c>--instance</c>).
/// </summary>
public sealed class WidgetEssai : WidgetPose
{
    private static readonly ReglageTexte Titre = new("titre", "Titre", Groupes.Affichage, "Essai", longueurMax: 20);
    private static readonly ReglageInterrupteur Memoire = new("memoire", "Mémoire", Groupes.Affichage, defaut: true);
    private static readonly ReglageChoix Chiffres = new("chiffres", "Chiffres", Groupes.Design,
        [new Option("normal", "Normaux"), new Option("gros", "Gros")], "normal");
    private static readonly ReglageNombre Jauges = new("jauges", "Jauges", Groupes.Design, 3, 1, 8, 1, "px");
    private static readonly ReglageCouleur Accent = new("accent", "Couleur", Groupes.Couleur, "#7CE0B5");

    public override string Id => "essai";
    public override string Nom => "Essai";
    public override bool EssaiSeulement => true;
    public override Size Taille => new(240, 128);
    public override IReadOnlyList<Reglage> Reglages => [Titre, Memoire, Chiffres, Jauges, Accent];

    public override FrameworkElement CreerApercu() => Carte(Titre.Defaut, Memoire.Defaut, Chiffres.Defaut, Jauges.Defaut, Accent.Defaut);

    protected override FrameworkElement CreerContenu(ContexteWidget contexte)
    {
        var contenu = new ContentControl();
        void Remplir() => contenu.Content = Carte(contexte.Valeur(Titre), contexte.Valeur(Memoire),
            contexte.Valeur(Chiffres), contexte.Valeur(Jauges), contexte.Valeur(Accent));
        Remplir();
        contexte.ReglageChange += _ => Remplir();
        return contenu;
    }

    private static FrameworkElement Carte(string nom, bool memoire, string chiffres, double jauges, string accent)
    {
        var couleur = new SolidColorBrush((Color)ColorConverter.ConvertFromString(accent));
        var taille = chiffres == "gros" ? 18 : 14;
        var titre = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var etat = new TextBlock { Text = "32/32", FontSize = 13, Foreground = couleur };
        DockPanel.SetDock(etat, Dock.Right);
        titre.Children.Add(etat);
        titre.Children.Add(new TextBlock { Text = nom, FontSize = 13, FontWeight = FontWeights.Medium, Foreground = Verre.Doux });

        var carte = new StackPanel { Children = { titre, Ligne("Processeur", "12 %", taille), Jauge(0.12, jauges, couleur) } };
        if (memoire)
        {
            carte.Children.Add(Ligne("Mémoire", "41 %", taille));
            carte.Children.Add(Jauge(0.41, jauges, couleur));
        }
        return carte;
    }

    private static DockPanel Ligne(string nom, string valeur, double taille)
    {
        var ligne = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var v = new TextBlock { Text = valeur, FontSize = taille, VerticalAlignment = VerticalAlignment.Bottom };
        DockPanel.SetDock(v, Dock.Right);
        ligne.Children.Add(v);
        ligne.Children.Add(new TextBlock { Text = nom, FontSize = 14, Foreground = Verre.Doux, VerticalAlignment = VerticalAlignment.Bottom });
        return ligne;
    }

    private static Grid Jauge(double part, double epaisseur, Brush couleur)
    {
        var jauge = new Grid { Height = epaisseur, Margin = new Thickness(0, 5, 0, 0) };
        jauge.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(part, GridUnitType.Star) });
        jauge.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - part, GridUnitType.Star) });
        var fond = new Border { CornerRadius = new CornerRadius(epaisseur / 2), Background = Verre.Filet };
        Grid.SetColumnSpan(fond, 2);
        jauge.Children.Add(fond);
        jauge.Children.Add(new Border { CornerRadius = new CornerRadius(epaisseur / 2), Background = couleur });
        return jauge;
    }
}
