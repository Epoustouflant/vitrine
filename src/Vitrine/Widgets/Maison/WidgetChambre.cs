using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Vitrine.Coeur.Maison;
using Vitrine.Coeur.Modules;

namespace Vitrine.Widgets.Maison;

/// <summary>
/// Le climat de la chambre (maquette <c>bureau.html</c>, « Chambre ») : température en gros,
/// humidité, CO₂ dans l'en-tête, en couleur au-dessus du seuil d'alerte. Capteurs de Home Assistant.
/// </summary>
public sealed class WidgetChambre : WidgetMaison
{
    private const string GroupeCapteurs = "Capteurs";

    private static readonly ReglageTexte Titre = new("titre", "Titre", Groupes.Affichage, "Chambre", longueurMax: 24);
    private static readonly ReglageInterrupteur Humidite = new("humidite", "Humidité", Groupes.Affichage, defaut: true);
    private static readonly ReglageInterrupteur Co2 = new("co2", "CO₂", Groupes.Affichage, defaut: true);
    private static readonly ReglageChoix Chiffres = new("chiffres", "Chiffres", Groupes.Design,
        [new Option("normal", "Normaux"), new Option("gros", "Gros")], "normal");
    private static readonly ReglageCouleur Alerte = new("couleur", "CO₂ trop haut", Groupes.Couleur, "#D6B06E")
    {
        Aide = "Couleur du CO₂ au-dessus du seuil",
    };
    private static readonly ReglageNombre Seuil = new("seuil", "Seuil CO₂", Groupes.Couleur, 1200, 600, 2000, 100, "ppm");

    private static readonly ReglageTexte EntiteTemperature = new("entite.temperature", "Température", GroupeCapteurs,
        "sensor.capteur_temperature_et_humidite_temperature", 100);
    private static readonly ReglageTexte EntiteHumidite = new("entite.humidite", "Humidité", GroupeCapteurs,
        "sensor.capteur_temperature_et_humidite_humidity", 100);
    private static readonly ReglageTexte EntiteCo2 = new("entite.co2", "CO₂", GroupeCapteurs, "sensor.capteur_co2_co2", 100);

    private TextBlock? _co2;
    private Run? _temperature;
    private TextBlock? _humidite;

    public override string Id => "chambre";
    public override string Nom => "Chambre";
    public override Size Taille => new(315, 118);

    protected override IReadOnlyList<Reglage> ReglagesPropres =>
        [Titre, Humidite, Co2, Chiffres, Alerte, Seuil, EntiteTemperature, EntiteHumidite, EntiteCo2];

    protected override bool EstUneEntite(Reglage reglage) =>
        reglage == EntiteTemperature || reglage == EntiteHumidite || reglage == EntiteCo2;

    protected override IReadOnlyCollection<string> Entites(ContexteWidget c) =>
        [c.Valeur(EntiteTemperature), c.Valeur(EntiteHumidite), c.Valeur(EntiteCo2)];

    public override FrameworkElement CreerApercu()
    {
        // Valeurs de la maquette : l'aperçu ne se connecte pas.
        var carte = Carte(Titre.Defaut, Humidite.Defaut, Co2.Defaut, Chiffres.Defaut);
        carte.Co2.Text = "CO₂ 820";
        carte.Temperature.Text = "21,4";
        carte.Humidite.Text = "48 %";
        return carte.Racine;
    }

    protected override FrameworkElement Construire(ContexteWidget c)
    {
        var carte = Carte(c.Valeur(Titre), c.Valeur(Humidite), c.Valeur(Co2), c.Valeur(Chiffres));
        (_co2, _temperature, _humidite) = (carte.Co2, carte.Temperature, carte.Humidite);
        return carte.Racine;
    }

    protected override void Actualiser(ContexteWidget c)
    {
        if (_co2 is null || _temperature is null || _humidite is null) return;
        var co2 = Maison?.Lire(c.Valeur(EntiteCo2));
        _co2.Text = $"CO₂ {TextesMaison.Entier(co2)}";
        _co2.Foreground = co2?.Valeur >= c.Valeur(Seuil)
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(c.Valeur(Alerte)))
            : Verre.Doux;
        _temperature.Text = TextesMaison.Temperature(Maison?.Lire(c.Valeur(EntiteTemperature)));
        _humidite.Text = TextesMaison.Pourcent(Maison?.Lire(c.Valeur(EntiteHumidite)));
    }

    private static (FrameworkElement Racine, TextBlock Co2, Run Temperature, TextBlock Humidite) Carte(
        string titre, bool humidite, bool co2, string chiffres)
    {
        var (entete, valeurCo2) = Entete(titre);
        valeurCo2.Text = $"CO₂ {TextesMaison.Inconnu}";
        valeurCo2.Visibility = co2 ? Visibility.Visible : Visibility.Collapsed;

        var gros = chiffres == "gros" ? 50 : 42;
        var valeurTemperature = new Run(TextesMaison.Inconnu);
        var temperature = new TextBlock
        {
            FontSize = gros,
            FontWeight = FontWeights.Light,
            FontStretch = FontStretches.Condensed,
            LineHeight = gros,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Inlines = { valeurTemperature, new Run("°C") { FontSize = gros * 20 / 42, Foreground = Verre.Doux } },
        };

        var valeurHumidite = new TextBlock { Text = TextesMaison.Inconnu, FontSize = 14 };
        var ligne = new DockPanel { Margin = new Thickness(0, 8, 0, 0), Visibility = humidite ? Visibility.Visible : Visibility.Collapsed };
        DockPanel.SetDock(valeurHumidite, Dock.Right);
        ligne.Children.Add(valeurHumidite);
        ligne.Children.Add(new TextBlock { Text = "Humidité", FontSize = 14, Foreground = Verre.Doux });

        return (new StackPanel { Children = { entete, temperature, ligne } }, valeurCo2, valeurTemperature, valeurHumidite);
    }
}
