using System.Text.Json.Nodes;
using Vitrine.Coeur.Maison;

namespace Vitrine.Tests.Maison;

public sealed class TextesMaisonTests
{
    private static EtatEntite Etat(string etat, string attributs = "{}") => new(etat, JsonNode.Parse(attributs)!.AsObject());

    [Theory]
    [InlineData("21.43", "21,4")]
    [InlineData("22", "22,0")]
    [InlineData("unavailable", "—")]
    public void La_temperature_a_une_decimale_a_la_francaise(string etat, string attendu) =>
        Assert.Equal(attendu, TextesMaison.Temperature(Etat(etat)));

    [Fact]
    public void Une_entite_absente_s_affiche_en_tiret() => Assert.Equal("—", TextesMaison.Temperature(null));

    [Theory]
    [InlineData("53", "53 %")]
    [InlineData("52.6", "53 %")]
    [InlineData("unknown", "—")]
    public void L_humidite_est_arrondie_en_pourcent(string etat, string attendu) =>
        Assert.Equal(attendu, TextesMaison.Pourcent(Etat(etat)));

    [Fact]
    public void Le_co2_est_un_entier() => Assert.Equal("922", TextesMaison.Entier(Etat("922.0")));

    [Fact]
    public void Une_lampe_allumee_donne_son_intensite_en_pourcent()
    {
        var lampe = TextesMaison.Lampe(Etat("on", """{"brightness":102}"""));
        Assert.Equal((true, "40 %"), (lampe.Allumee, lampe.Texte));
    }

    [Fact]
    public void Une_lampe_sans_intensite_est_allumee_ou_eteinte()
    {
        Assert.Equal((true, "Allumée"), Couple(TextesMaison.Lampe(Etat("on"))));
        Assert.Equal((false, "Éteinte"), Couple(TextesMaison.Lampe(Etat("off"))));
        Assert.Equal((false, "Injoignable"), Couple(TextesMaison.Lampe(Etat("unavailable"))));
        Assert.Equal((false, "Introuvable"), Couple(TextesMaison.Lampe(null)));
    }

    private static (bool, string) Couple(EtatLampe l) => (l.Allumee, l.Texte);

    [Fact]
    public void Une_lampe_allumee_au_plus_bas_montre_au_moins_1_pour_cent() =>
        Assert.Equal("1 %", TextesMaison.Lampe(Etat("on", """{"brightness":1}""")).Texte);

    [Theory]
    [InlineData("open", 100, "Ouvert à 100 %")]
    [InlineData("open", 40, "Ouvert à 40 %")]
    [InlineData("closed", 0, "Fermé")]
    [InlineData("opening", 30, "S'ouvre… 30 %")]
    [InlineData("closing", 70, "Se ferme… 70 %")]
    public void Le_volet_dit_ou_il_en_est(string etat, int position, string attendu) =>
        Assert.Equal(attendu, TextesMaison.Volet(Etat(etat, $$"""{"current_position":{{position}}}""")));

    [Fact]
    public void Un_volet_injoignable_le_dit() => Assert.Equal("Injoignable", TextesMaison.Volet(Etat("unavailable")));

    [Theory]
    [InlineData(0, "Aucune allumée")]
    [InlineData(1, "1 allumée")]
    [InlineData(2, "2 allumées")]
    public void Tout_eteindre_compte_les_lampes_allumees(int nombre, string attendu) =>
        Assert.Equal(attendu, TextesMaison.Allumees(nombre));

    [Fact]
    public void Chaque_etat_de_la_connexion_dit_quoi_faire()
    {
        Assert.Contains("Réglages", TextesMaison.Connexion(EtatConnexion.SansJeton, null));
        Assert.Contains("neuf", TextesMaison.Connexion(EtatConnexion.JetonRefuse, null));
        Assert.Equal("Home Assistant injoignable : nouvel essai dans 30 s.",
            TextesMaison.Connexion(EtatConnexion.Injoignable, TimeSpan.FromSeconds(30)));
        Assert.Contains("adresse", TextesMaison.Connexion(EtatConnexion.AdresseInvalide, null), StringComparison.OrdinalIgnoreCase);
        Assert.Null(TextesMaison.Connexion(EtatConnexion.Connectee, null));
    }

    [Theory]
    [InlineData("http://192.168.1.48:8123", "ws://192.168.1.48:8123/api/websocket")]
    [InlineData("https://hassos.suupreme.fr/", "wss://hassos.suupreme.fr/api/websocket")]
    [InlineData("192.168.1.48:8123", "ws://192.168.1.48:8123/api/websocket")]
    [InlineData("ws://ha:8123/api/websocket", "ws://ha:8123/api/websocket")]
    public void L_adresse_saisie_donne_celle_de_la_websocket(string saisie, string attendu) =>
        Assert.Equal(attendu, AdresseHomeAssistant.WebSocket(saisie)?.ToString());

    [Theory]
    [InlineData("")]
    [InlineData("ftp://ha")]
    [InlineData("pas une adresse")]
    public void Une_adresse_inutilisable_est_refusee(string saisie) => Assert.Null(AdresseHomeAssistant.WebSocket(saisie));
}
