using Vitrine.Coeur.Dossiers;
using Vitrine.Coeur.Modules;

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
        editeur.Changer(ReglagesDossier.Delai, "0.5");

        Assert.Equal("#B79CFF", editeur.Valeur(ReglagesDossier.Couleur));
        Assert.Equal("0.5", editeur.Valeur(ReglagesDossier.Delai));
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
        editeur.Changer(ReglagesDossier.Vue, "liste");

        editeur.ToutParDefaut();

        Assert.Equal("icones", editeur.Valeur(ReglagesDossier.Vue));
        Assert.Equal("Jeux", jeux.Nom);
    }

    [Fact]
    public void Un_dossier_neuf_s_ouvre_au_survol_en_trois_dixiemes_et_montre_ses_icones()
    {
        var editeur = new EditeurDossier(new Dossier { Id = "d1", Nom = "Jeux" }, () => { });

        Assert.Equal("survol", editeur.Valeur(ReglagesDossier.Ouvrir));
        Assert.Equal(TimeSpan.FromMilliseconds(300), ReglagesDossier.DureeDelai(editeur.Valeur(ReglagesDossier.Delai)));
        Assert.Equal("icones", editeur.Valeur(ReglagesDossier.Vue));
        Assert.Equal(["0.1", "0.2", "0.3", "0.4", "0.5"], ReglagesDossier.Delai.Options.Select(o => o.Valeur));
    }

    [Fact]
    public void Un_ancien_delai_retenu_d_une_seconde_revient_au_defaut()
    {
        var jeux = new Dossier { Id = "d1", Nom = "Jeux", Reglages = new() { ["delai"] = "1" } };

        Assert.Equal("0.3", new EditeurDossier(jeux, () => { }).Valeur(ReglagesDossier.Delai));
    }

    [Fact]
    public void Un_dossier_a_le_flou_et_l_opacite_de_la_plaque_des_widgets()
    {
        var editeur = new EditeurDossier(new Dossier { Id = "d1", Nom = "Jeux" }, () => { });

        Assert.Contains(Plaque.Flou, editeur.Reglages);
        Assert.Contains(Plaque.Opacite, editeur.Reglages);
        Assert.Equal(Plaque.Flou.Defaut, editeur.Valeur(Plaque.Flou));
        Assert.Equal(Plaque.Opacite.Defaut, editeur.Valeur(Plaque.Opacite));
    }

    [Fact]
    public void Ramener_le_flou_a_zero_ne_touche_qu_au_flou_comme_pour_un_widget()
    {
        var editeur = new EditeurDossier(new Dossier { Id = "d1", Nom = "Jeux" }, () => { });
        editeur.Changer(Plaque.Opacite, 30);
        var annonces = new List<Reglage>();
        editeur.Change += annonces.Add;

        editeur.Changer(Plaque.Flou, 0);
        editeur.Changer(Plaque.Flou, 12);

        Assert.Equal(12, editeur.Valeur(Plaque.Flou));
        Assert.Equal(30, editeur.Valeur(Plaque.Opacite));
        Assert.Equal([Plaque.Flou, Plaque.Flou], annonces);
    }
}
