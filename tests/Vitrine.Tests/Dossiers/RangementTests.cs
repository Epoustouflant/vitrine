using Vitrine.Coeur.Dossiers;

namespace Vitrine.Tests.Dossiers;

public class RangementTests
{
    private const string Perso = @"C:\Users\leoml\Desktop\";
    private const string Public = @"C:\Users\Public\Desktop\";

    private static List<string> Noms(Dossier d) => d.Elements.Select(Rangement.NomFichier).ToList();

    [Fact]
    public void La_premiere_fois_tout_le_bureau_va_dans_Arrivees_par_ordre_alphabetique()
    {
        var r = new Rangement(new EtatDossiers());

        r.Accorder([Perso + "Zotero.lnk", Public + "Anki.lnk", Perso + "notes.txt"]);

        Assert.Single(r.Dossiers);
        Assert.Equal("Arrivées", r.Arrivees.Nom);
        Assert.Equal(["Anki.lnk", "notes.txt", "Zotero.lnk"], Noms(r.Arrivees));
    }

    [Fact]
    public void Une_icone_nouvelle_arrive_a_la_fin_d_Arrivees_et_une_icone_disparue_quitte_son_dossier()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Perso + "b.lnk", Perso + "c.lnk"]);
        var jeux = r.Creer("Jeux");
        r.Deplacer(Perso + "c.lnk", jeux.Id);

        var change = r.Accorder([Perso + "b.lnk", Perso + "a.lnk"]);

        Assert.True(change);
        Assert.Equal(["b.lnk", "a.lnk"], Noms(r.Arrivees));
        Assert.Empty(jeux.Elements);
        Assert.False(r.Accorder([Perso + "b.lnk", Perso + "a.lnk"]));
    }

    [Fact]
    public void Les_chemins_se_comparent_sans_la_casse_comme_Windows()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Perso + "Anki.lnk"]);

        Assert.False(r.Accorder([Perso.ToUpperInvariant() + "ANKI.LNK"]));
        Assert.Same(r.Arrivees, r.DossierDe(Perso + "anki.lnk"));
    }

    [Fact]
    public void Deplacer_range_l_icone_a_la_place_voulue_et_Retirer_la_rend_a_Arrivees()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Perso + "a.lnk", Perso + "b.lnk", Perso + "c.lnk"]);
        var jeux = r.Creer("Jeux");
        r.Deplacer(Perso + "a.lnk", jeux.Id);
        r.Deplacer(Perso + "b.lnk", jeux.Id);
        r.Deplacer(Perso + "c.lnk", jeux.Id, index: 1);

        Assert.Equal(["a.lnk", "c.lnk", "b.lnk"], Noms(jeux));

        r.Retirer(Perso + "c.lnk");

        Assert.Equal(["a.lnk", "b.lnk"], Noms(jeux));
        Assert.Equal(["c.lnk"], Noms(r.Arrivees));
    }

    [Fact]
    public void Une_icone_renommee_garde_sa_place()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Perso + "a.lnk", Perso + "b.lnk"]);
        var jeux = r.Creer("Jeux");
        r.Deplacer(Perso + "a.lnk", jeux.Id);
        r.Deplacer(Perso + "b.lnk", jeux.Id);

        r.Renomme(Perso + "a.lnk", Perso + "z.lnk");

        Assert.Equal(["z.lnk", "b.lnk"], Noms(jeux));
    }

    [Fact]
    public void Supprimer_un_dossier_rend_ses_icones_a_Arrivees_mais_Arrivees_reste()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Perso + "a.lnk", Perso + "b.lnk"]);
        var jeux = r.Creer("Jeux");
        r.Deplacer(Perso + "a.lnk", jeux.Id);

        r.Supprimer(jeux.Id);
        r.Supprimer(Rangement.IdArrivees);

        Assert.Equal(["Arrivées"], r.Dossiers.Select(d => d.Nom));
        Assert.Equal(["b.lnk", "a.lnk"], Noms(r.Arrivees));
    }

    [Fact]
    public void Un_etat_relu_garde_dossiers_et_ordre_et_retrouve_Arrivees_si_elle_manque()
    {
        var etat = new EtatDossiers
        {
            Dossiers = [new Dossier { Id = "jeux", Nom = "Jeux", Elements = [Perso + "a.lnk", Perso + "a.lnk"] }],
        };
        var r = new Rangement(etat);

        r.Accorder([Perso + "a.lnk", Perso + "b.lnk"]);

        Assert.Equal(["Jeux", "Arrivées"], r.Dossiers.Select(d => d.Nom));
        Assert.Equal(["a.lnk"], Noms(r.Dossiers[0]));
        Assert.Equal(["b.lnk"], Noms(r.Arrivees));
    }

    [Fact]
    public void Chaque_dossier_cree_a_son_identifiant_et_un_dossier_inconnu_est_refuse()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Perso + "a.lnk"]);

        var a = r.Creer("Jeux");
        var b = r.Creer("Jeux");

        Assert.NotEqual(a.Id, b.Id);
        Assert.Throws<ArgumentException>(() => r.Deplacer(Perso + "a.lnk", "inconnu"));
    }

    [Fact]
    public void Le_nom_affiche_retire_l_extension_des_raccourcis()
    {
        Assert.Equal("Anki", Rangement.NomAffiche(Perso + "Anki.lnk"));
        Assert.Equal("PayPal", Rangement.NomAffiche(Perso + "PayPal.url"));
        Assert.Equal("notes.txt", Rangement.NomAffiche(Perso + "notes.txt"));
        Assert.Equal("Tor Browser", Rangement.NomAffiche(Perso + "Tor Browser"));
    }
}
