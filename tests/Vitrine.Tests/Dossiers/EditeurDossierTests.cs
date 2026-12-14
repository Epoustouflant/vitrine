using Vitrine.Coeur.Dossiers;

namespace Vitrine.Tests.Dossiers;

public class EditeurDossierTests
{
    [Fact]
    public void Le_panneau_change_les_reglages_du_dossier_seul_et_le_previent()
    {
        var jeux = new Dossier { Id = "d1", Nom = "Jeux" };
        var autre = new Dossier { Id = "d2", Nom = "Outils" };
        var enregistre = 0;
        var changes = new List<string>();
        var editeur = new EditeurDossier(jeux, () => enregistre++);
        editeur.Change += r => changes.Add(r.Cle);

        editeur.Changer(ReglagesDossier.Couleur, "#B79CFF");
        editeur.Changer(ReglagesDossier.Delai, "2");

        Assert.Equal("#B79CFF", editeur.Valeur(ReglagesDossier.Couleur));
        Assert.Equal("2", editeur.Valeur(ReglagesDossier.Delai));
        Assert.Equal("#6EB8FF", new EditeurDossier(autre, () => { }).Valeur(ReglagesDossier.Couleur));
        Assert.Equal(2, enregistre);
        Assert.Equal(["couleur", "delai"], changes);
    }

    [Fact]
    public void Le_nom_du_panneau_est_celui_du_dossier_et_ne_reste_jamais_vide()
    {
        var jeux = new Dossier { Id = "d1", Nom = "Jeux" };
        var editeur = new EditeurDossier(jeux, () => { });

        Assert.Equal("Jeux", editeur.Valeur(ReglagesDossier.Nom));
        editeur.Changer(ReglagesDossier.Nom, "  Jeux vidéo ");
        Assert.Equal("Jeux vidéo", jeux.Nom);
        Assert.Equal("Jeux vidéo", editeur.Nom);

        editeur.Changer(ReglagesDossier.Nom, "   ");
        Assert.Equal("Jeux vidéo", jeux.Nom);
    }

    [Fact]
    public void Par_defaut_remet_les_reglages_mais_garde_le_nom()
    {
        var jeux = new Dossier { Id = "d1", Nom = "Jeux" };
        var editeur = new EditeurDossier(jeux, () => { });
        editeur.Changer(ReglagesDossier.Vue, "icones");

        editeur.ToutParDefaut();

        Assert.Equal("liste", editeur.Valeur(ReglagesDossier.Vue));
        Assert.Equal("Jeux", jeux.Nom);
    }
}
