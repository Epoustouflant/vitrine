using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

/// <summary>Un réglage commun à plusieurs widgets (l'adresse et le jeton de Home Assistant).</summary>
public sealed class ReglagesPartagesTests : IDisposable
{
    private static readonly ReglageTexte Adresse = new("adresse", "Adresse", "Home Assistant", "http://ha:8123") { Partage = "maison" };
    private static readonly ReglageTexte Titre = new("titre", "Titre", Groupes.Affichage, "Chambre");

    private readonly DossierTemporaire _dossier = new();
    private readonly ServicesFactices _services;

    public ReglagesPartagesTests() => _services = new ServicesFactices(new Journal(_dossier.Chemins.Journal));

    public void Dispose() => _dossier.Dispose();

    private GestionnaireWidgets Gestionnaire(params IWidget[] widgets)
    {
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        return new GestionnaireWidgets(widgets, magasin, _services);
    }

    private static WidgetFactice Widget(string id) => new(id, id) { ReglagesDeclares = [Titre, Adresse] };

    [Fact]
    public void Un_reglage_partage_change_dans_un_widget_vaut_pour_l_autre_et_est_retenu()
    {
        Gestionnaire(Widget("chambre"), Widget("lumieres")).Changer("chambre", Adresse, "http://192.168.1.48:8123");

        var g = Gestionnaire(Widget("chambre"), Widget("lumieres"));
        Assert.Equal("http://192.168.1.48:8123", g.Valeur("lumieres", Adresse));
        Assert.Equal("http://192.168.1.48:8123", g.Valeur("chambre", Adresse));
    }

    [Fact]
    public void Un_reglage_partage_previent_chaque_widget_allume_qui_le_declare()
    {
        var chambre = Widget("chambre");
        var lumieres = Widget("lumieres");
        var g = Gestionnaire(chambre, lumieres);
        g.Allumer("chambre");
        g.Allumer("lumieres");
        var prevenus = new List<string>();
        chambre.Contexte!.ReglageChange += _ => prevenus.Add("chambre");
        lumieres.Contexte!.ReglageChange += _ => prevenus.Add("lumieres");

        g.Changer("lumieres", Adresse, "http://autre:8123");

        Assert.Equal(["chambre", "lumieres"], prevenus.Order());
        Assert.Equal("http://autre:8123", chambre.Contexte.Valeur(Adresse));
    }

    [Fact]
    public void Remettre_un_widget_par_defaut_garde_les_reglages_partages()
    {
        var g = Gestionnaire(Widget("chambre"), Widget("lumieres"));
        g.Changer("chambre", Adresse, "http://192.168.1.48:8123");
        g.Changer("chambre", Titre, "Ma chambre");

        g.ToutParDefaut("chambre");

        Assert.Equal("Chambre", g.Valeur("chambre", Titre));
        Assert.Equal("http://192.168.1.48:8123", g.Valeur("chambre", Adresse));
    }

    [Fact]
    public void Un_secret_est_retenu_tel_que_le_panneau_le_donne_deja_chiffre()
    {
        var jeton = new ReglageSecret("jeton", "Jeton", "Home Assistant") { Partage = "maison" };
        var g = Gestionnaire(new WidgetFactice("w", "W") { ReglagesDeclares = [jeton] });

        Assert.Equal("", g.Valeur("w", jeton));
        g.Changer("w", jeton, "  AQAAANCMnd8==  ");
        Assert.Equal("AQAAANCMnd8==", g.Valeur("w", jeton));
    }
}
