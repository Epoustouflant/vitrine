using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Vitrine.Coeur.Maison;
using Vitrine.Coeur.Modules;
using Path = System.Windows.Shapes.Path;

namespace Vitrine.Widgets.Maison;

/// <summary>
/// Les lumières de la chambre et le volet (maquette <c>bureau.html</c>, « Lumières ») : une tuile
/// par lampe (clic : allumer ou éteindre ; molette : intensité), « Tout éteindre », et le volet
/// (▲ ouvrir, ■ arrêter, ▼ fermer). Les états viennent de Home Assistant, poussés.
/// </summary>
public sealed class WidgetLumieres : WidgetMaison
{
    private const string Ampoule = "M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.7.7 1 1.5 1 2.5h6c0-1 .3-1.8 1-2.5A6 6 0 0 0 12 3z";
    private const int PasMolette = 10; // % d'intensité par cran

    private static readonly ReglageTexte Titre = new("titre", "Titre", Groupes.Affichage, "Lumières", longueurMax: 24);
    private static readonly ReglageInterrupteur ToutEteindre = new("tout-eteindre", "Tout éteindre", Groupes.Affichage, defaut: true);
    private static readonly ReglageCouleur Allumee = new("couleur", "Lampe allumée", Groupes.Couleur, "#FFC46E",
        ["#FFC46E", .. ReglageCouleur.NuancierVitrine]);

    private static readonly (ReglageTexte Nom, ReglageTexte Entite)[] Lampes =
    [
        Lampe(1, "Chevet", "light.smart_light_2304237583208459010148e1e9c48ec1"),
        Lampe(2, "Bureau", "light.yeelink_de_594306655_lamp4_s_2_light"),
        Lampe(3, "Imprimante", "light.p1s_01p00c4b2400278_lumiere_de_la_chambre"),
    ];

    private static readonly ReglageTexte NomVolet = new("volet.nom", "Nom", "Volet", "Volet Léo", 24);
    private static readonly ReglageTexte EntiteVolet = new("volet.entite", "Entité", "Volet", "cover.volet_leo", 100)
    {
        Aide = "Vide : pas de volet",
    };

    private static (ReglageTexte, ReglageTexte) Lampe(int n, string nom, string entite) =>
    (
        new($"lampe{n}.nom", "Nom", $"Lampe {n}", nom, 24),
        new($"lampe{n}.entite", "Entité", $"Lampe {n}", entite, 100) { Aide = "Vide : pas de tuile" }
    );

    private readonly List<(string Entite, Tuile Tuile)> _tuiles = [];
    private Tuile? _toutEteindre;
    private TextBlock? _etatVolet;

    public override string Id => "lumieres";
    public override string Nom => "Lumières";
    public override Size Taille => new(315, 214);

    protected override IReadOnlyList<Reglage> ReglagesPropres =>
        [Titre, ToutEteindre, Allumee, .. Lampes.SelectMany(l => new Reglage[] { l.Nom, l.Entite }), NomVolet, EntiteVolet];

    protected override bool EstUneEntite(Reglage reglage) => reglage == EntiteVolet || Lampes.Any(l => l.Entite == reglage);

    protected override IReadOnlyCollection<string> Entites(ContexteWidget c) =>
        [.. Lampes.Select(l => c.Valeur(l.Entite)), c.Valeur(EntiteVolet)];

    public override FrameworkElement CreerApercu()
    {
        // Valeurs de la maquette : l'aperçu ne se connecte pas.
        var couleur = Pinceau(Allumee.Defaut);
        var tuiles = Lampes.Select(l => new Tuile(l.Nom.Defaut)).ToList();
        tuiles[0].Montrer(new EtatLampe(true, true, "40 %"), couleur);
        foreach (var t in tuiles.Skip(1)) t.Montrer(new EtatLampe(false, true, "Éteinte"), couleur);
        var tout = new Tuile("Tout éteindre");
        tout.Montrer(new EtatLampe(false, true, TextesMaison.Allumees(1)), couleur);
        var volet = new TextBlock { Text = "Ouvert à 100 %" };
        return Carte(Titre.Defaut, [.. tuiles, tout], NomVolet.Defaut, volet, null);
    }

    protected override FrameworkElement Construire(ContexteWidget c)
    {
        _tuiles.Clear();
        var tuiles = new List<Tuile>();
        foreach (var (nom, entite) in Lampes)
        {
            var id = c.Valeur(entite);
            if (id == "") continue;
            var tuile = new Tuile(c.Valeur(nom));
            tuile.MouseLeftButtonUp += (_, e) => Agir(e, tuile, () => Maison?.Appeler("light", "toggle", [id]));
            tuile.MouseWheel += (_, e) => Molette(e, id);
            _tuiles.Add((id, tuile));
            tuiles.Add(tuile);
        }
        _toutEteindre = null;
        if (c.Valeur(ToutEteindre) && _tuiles.Count > 0)
        {
            var tout = _toutEteindre = new Tuile("Tout éteindre");
            tout.MouseLeftButtonUp += (_, e) => Agir(e, tout, () =>
            {
                var allumees = _tuiles.Where(t => TextesMaison.Lampe(Maison?.Lire(t.Entite)).Allumee).Select(t => t.Entite).ToList();
                if (allumees.Count > 0) Maison?.Appeler("light", "turn_off", allumees);
            });
            tuiles.Add(tout);
        }

        var volet = c.Valeur(EntiteVolet);
        _etatVolet = volet == "" ? null : new TextBlock { Text = TextesMaison.Inconnu };
        return Carte(c.Valeur(Titre), tuiles, c.Valeur(NomVolet), _etatVolet,
            volet == "" ? null : service => Maison?.Appeler("cover", service, [volet]));
    }

    protected override void Actualiser(ContexteWidget c)
    {
        var couleur = Pinceau(c.Valeur(Allumee));
        var allumees = 0;
        foreach (var (entite, tuile) in _tuiles)
        {
            var etat = TextesMaison.Lampe(Maison?.Lire(entite));
            if (etat.Allumee) allumees++;
            tuile.Montrer(etat, couleur);
        }
        _toutEteindre?.Montrer(new EtatLampe(false, true, TextesMaison.Allumees(allumees)), couleur);
        if (_etatVolet is not null) _etatVolet.Text = TextesMaison.Volet(Maison?.Lire(c.Valeur(EntiteVolet)));
    }

    private static void Agir(MouseButtonEventArgs e, FrameworkElement source, Action action)
    {
        if (EnPlacement(source)) return;
        e.Handled = true;
        action();
    }

    private void Molette(MouseWheelEventArgs e, string entite)
    {
        var etat = Maison?.Lire(entite);
        // Seulement une lampe allumée et réglable : la molette ne l'allume pas par mégarde.
        if (etat is null || etat.Etat != "on" || etat.Nombre("brightness") is null) return;
        e.Handled = true;
        var pas = e.Delta > 0 ? PasMolette : -PasMolette;
        // Pas en dessous de 1 % : la molette n'éteint pas.
        if (pas < 0 && etat.Nombre("brightness") <= 255 * PasMolette / 100.0)
        {
            Maison?.Appeler("light", "turn_on", [entite], new JsonObject { ["brightness_pct"] = 1 });
            return;
        }
        Maison?.Appeler("light", "turn_on", [entite], new JsonObject { ["brightness_step_pct"] = pas });
    }

    private static FrameworkElement Carte(string titre, IReadOnlyList<Tuile> tuiles, string nomVolet, TextBlock? etatVolet,
        Action<string>? volet)
    {
        var (entete, _) = Entete(titre);
        var grille = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        grille.ColumnDefinitions.Add(new ColumnDefinition());
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        grille.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < tuiles.Count; i++)
        {
            if (i % 2 == 0)
            {
                if (i > 0) grille.RowDefinitions.Add(new RowDefinition { Height = new GridLength(6) });
                grille.RowDefinitions.Add(new RowDefinition());
            }
            Grid.SetRow(tuiles[i], i / 2 * 2);
            Grid.SetColumn(tuiles[i], i % 2 * 2);
            grille.Children.Add(tuiles[i]);
        }

        var carte = new StackPanel { Children = { entete, grille } };
        if (etatVolet is not null) carte.Children.Add(Volet(nomVolet, etatVolet, volet));
        return carte;
    }

    private static DockPanel Volet(string nom, TextBlock etat, Action<string>? agir)
    {
        var ligne = new DockPanel { Margin = new Thickness(4, 14, 4, 0) };
        var boutons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (signe, service, aide) in new[]
                 {
                     ("▲", "open_cover", "Ouvrir"), ("■", "stop_cover", "Arrêter"), ("▼", "close_cover", "Fermer"),
                 })
        {
            var bouton = new Border
            {
                Width = 32,
                Height = 28,
                Margin = new Thickness(4, 0, 0, 0),
                CornerRadius = new CornerRadius(6),
                Background = Repos,
                Cursor = agir is null ? null : Cursors.Hand,
                ToolTip = aide,
                Child = new TextBlock
                {
                    Text = signe,
                    FontSize = 11,
                    FontFamily = new FontFamily("Segoe UI Symbol"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            if (agir is not null)
            {
                bouton.MouseEnter += (_, _) => bouton.Background = Verre.Choisi;
                bouton.MouseLeave += (_, _) => bouton.Background = Repos;
                bouton.MouseLeftButtonUp += (_, e) => Agir(e, bouton, () => agir(service));
            }
            boutons.Children.Add(bouton);
        }
        DockPanel.SetDock(boutons, Dock.Right);
        ligne.Children.Add(boutons);
        etat.FontSize = 12.5;
        etat.Foreground = Verre.Doux;
        ligne.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { new TextBlock { Text = nom, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis }, etat },
        });
        return ligne;
    }

    private static readonly Brush Repos = Gel(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
    private static readonly Brush FondTuile = Gel(Color.FromArgb(0x12, 0xFF, 0xFF, 0xFF));

    private static SolidColorBrush Pinceau(string couleur) => Gel((Color)ColorConverter.ConvertFromString(couleur));

    private static SolidColorBrush Gel(Color c)
    {
        var p = new SolidColorBrush(c);
        p.Freeze();
        return p;
    }

    /// <summary>Une tuile : ampoule, nom, état ; teintée de la couleur choisie quand la lampe est allumée.</summary>
    private sealed class Tuile : Border
    {
        private readonly Path _icone;
        private readonly TextBlock _etat;
        private Brush _fond = FondTuile;

        public Tuile(string nom)
        {
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(10, 9, 10, 9);
            Background = FondTuile;
            Cursor = Cursors.Hand;
            _icone = new Path
            {
                Data = Geometry.Parse(Ampoule),
                Stroke = Verre.Pale,
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 20,
                Height = 20,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 9, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            _etat = new TextBlock { FontSize = 12.5, Foreground = Verre.Doux, Text = TextesMaison.Inconnu };
            Child = new DockPanel
            {
                Children =
                {
                    _icone,
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        Children = { new TextBlock { Text = nom, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis }, _etat },
                    },
                },
            };
            MouseEnter += (_, _) => Background = Survole(_fond);
            MouseLeave += (_, _) => Background = _fond;
        }

        public void Montrer(EtatLampe etat, SolidColorBrush couleur)
        {
            _etat.Text = etat.Texte;
            _icone.Stroke = etat.Allumee ? couleur : Verre.Pale;
            _fond = etat.Allumee ? Gel(Color.FromArgb(0x33, couleur.Color.R, couleur.Color.G, couleur.Color.B)) : FondTuile;
            Background = IsMouseOver ? Survole(_fond) : _fond;
            Opacity = etat.Joignable ? 1 : 0.55;
        }

        private static Brush Survole(Brush fond) =>
            fond is SolidColorBrush s ? Gel(Color.FromArgb((byte)Math.Min(255, s.Color.A + 0x14), s.Color.R, s.Color.G, s.Color.B)) : fond;
    }
}
