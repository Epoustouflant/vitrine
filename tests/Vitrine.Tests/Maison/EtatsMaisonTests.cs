using System.Text.Json.Nodes;
using Vitrine.Coeur.Maison;

namespace Vitrine.Tests.Maison;

/// <summary>Les états poussés par <c>subscribe_entities</c> (format compressé de Home Assistant).</summary>
public sealed class EtatsMaisonTests
{
    private static JsonObject Json(string texte) => JsonNode.Parse(texte)!.AsObject();

    [Fact]
    public void Le_premier_envoi_donne_l_etat_et_les_attributs_de_chaque_entite()
    {
        var etats = new EtatsMaison();

        etats.Appliquer(Json("""{"a":{"light.chevet":{"s":"on","a":{"brightness":102,"friendly_name":"Lampe"},"c":"x","lc":1.0}}}"""));

        var chevet = etats.Lire("light.chevet")!;
        Assert.Equal("on", chevet.Etat);
        Assert.Equal(102, chevet.Nombre("brightness"));
        Assert.Null(etats.Lire("light.bureau"));
    }

    [Fact]
    public void Un_changement_remplace_l_etat_ajoute_et_retire_des_attributs()
    {
        var etats = new EtatsMaison();
        etats.Appliquer(Json("""{"a":{"light.chevet":{"s":"on","a":{"brightness":102,"color_mode":"rgb"}}}}"""));

        etats.Appliquer(Json("""{"c":{"light.chevet":{"+":{"s":"off","a":{"off_with_transition":false}},"-":{"a":["brightness"]}}}}"""));

        var chevet = etats.Lire("light.chevet")!;
        Assert.Equal("off", chevet.Etat);
        Assert.Null(chevet.Nombre("brightness"));
        Assert.Equal("rgb", chevet.Texte("color_mode"));
        Assert.Equal("False", chevet.Texte("off_with_transition"));
    }

    [Fact]
    public void Un_changement_d_attribut_seul_garde_l_etat()
    {
        var etats = new EtatsMaison();
        etats.Appliquer(Json("""{"a":{"cover.volet":{"s":"opening","a":{"current_position":20}}}}"""));

        etats.Appliquer(Json("""{"c":{"cover.volet":{"+":{"a":{"current_position":60}}}}}"""));

        Assert.Equal("opening", etats.Lire("cover.volet")!.Etat);
        Assert.Equal(60, etats.Lire("cover.volet")!.Nombre("current_position"));
    }

    [Fact]
    public void Une_entite_retiree_n_a_plus_d_etat()
    {
        var etats = new EtatsMaison();
        etats.Appliquer(Json("""{"a":{"sensor.co2":{"s":"820","a":{}}}}"""));

        etats.Appliquer(Json("""{"r":["sensor.co2"]}"""));

        Assert.Null(etats.Lire("sensor.co2"));
    }

    [Fact]
    public void Un_etat_numerique_se_lit_en_nombre_quelle_que_soit_la_culture()
    {
        var etats = new EtatsMaison();
        etats.Appliquer(Json("""{"a":{"sensor.t":{"s":"21.4","a":{}},"sensor.h":{"s":"unavailable","a":{}}}}"""));

        Assert.Equal(21.4, etats.Lire("sensor.t")!.Valeur);
        Assert.Null(etats.Lire("sensor.h")!.Valeur);
    }
}
