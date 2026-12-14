using System.Text.Json;
using Vitrine.Coeur.Dossiers;

namespace Vitrine.Tests.Dossiers;

/// <summary>
/// Le classement du bureau de Léo (docs/classement-bureau.json, fil 570) : des options du module
/// « dossiers » prêtes à poser dans reglages.json. Le cœur doit les relire telles quelles.
/// </summary>
public class ClassementBureauTests
{
    private static EtatDossiers Lire() =>
        JsonSerializer.Deserialize<EtatDossiers>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Dossiers", "classement-bureau.json")))!;

    [Fact]
    public void Le_coeur_relit_le_classement_sans_rien_perdre_ni_doubler()
    {
        var etat = Lire();
        var avant = etat.Dossiers.Sum(d => d.Elements.Count);

        var r = new Rangement(etat);

        Assert.Equal(69, avant);
        Assert.Equal(avant, r.Dossiers.Sum(d => d.Elements.Count));
        Assert.Equal(9, r.Dossiers.Count);
        Assert.Equal("Arrivées", r.Arrivees.Nom);
    }

    [Fact]
    public void Le_bureau_releve_est_deja_range_rien_ne_part_dans_Arrivees()
    {
        var etat = Lire();
        var bureau = etat.Dossiers.SelectMany(d => d.Elements).ToList();
        var r = new Rangement(etat);

        Assert.False(r.Accorder(bureau));
    }

    [Fact]
    public void Chaque_dossier_a_un_nom_valide_une_couleur_valide_et_pas_de_place_imposee()
    {
        foreach (var d in Lire().Dossiers)
        {
            Assert.Equal(d.Nom, ReglagesDossier.Nom.Corriger(d.Nom));
            var couleur = d.Reglages!["couleur"]!.GetValue<string>();
            Assert.Equal(couleur, ReglagesDossier.Couleur.Corriger(couleur));
            Assert.Null(d.Place);
        }
    }
}
