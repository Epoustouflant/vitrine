using Vitrine.Coeur.Dossiers;

namespace Vitrine.Tests.Dossiers;

public class DeroulementTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 10, 0, 0);
    private static DateTime A(double s) => T0.AddMilliseconds(Math.Round(s * 1000));

    [Fact]
    public void Au_survol_le_dossier_se_deroule_apres_le_delai()
    {
        var d = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(1));

        d.Entrer(A(0));
        Assert.Equal(EtatDeroulement.Attente, d.Etat);
        Assert.Equal(A(1), d.Echeance);

        d.Avancer(A(0.5));
        Assert.Equal(EtatDeroulement.Attente, d.Etat);
        d.Avancer(A(1));
        Assert.Equal(EtatDeroulement.Ouvert, d.Etat);
        Assert.Null(d.Echeance);
    }

    [Fact]
    public void Partir_avant_le_delai_annule_le_deroule()
    {
        var d = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(1));
        d.Entrer(A(0));

        d.Sortir(A(0.6));
        d.Avancer(A(2));

        Assert.Equal(EtatDeroulement.Ferme, d.Etat);
        Assert.Null(d.Echeance);
    }

    [Fact]
    public void La_liste_se_referme_trois_dixiemes_apres_le_depart_de_la_souris_sauf_si_elle_revient()
    {
        var d = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(1));
        d.Entrer(A(0));
        d.Avancer(A(1));

        // De la chemise à la liste : on sort de l'une, on entre dans l'autre aussitôt.
        d.Sortir(A(2));
        Assert.Equal(A(2.3), d.Echeance);
        d.Entrer(A(2.1));
        d.Avancer(A(2.5));
        Assert.Equal(EtatDeroulement.Ouvert, d.Etat);

        d.Sortir(A(3));
        d.Avancer(A(3.29));
        Assert.Equal(EtatDeroulement.Ouvert, d.Etat);
        d.Avancer(A(3.3));
        Assert.Equal(EtatDeroulement.Ferme, d.Etat);
    }

    [Fact]
    public void Un_clic_ouvre_tout_de_suite_et_un_second_referme()
    {
        var d = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(2));
        d.Entrer(A(0));

        d.Cliquer();
        Assert.Equal(EtatDeroulement.Ouvert, d.Etat);
        Assert.Null(d.Echeance);

        d.Cliquer();
        Assert.Equal(EtatDeroulement.Ferme, d.Etat);
    }

    [Fact]
    public void Ouvert_au_clic_le_survol_ne_deroule_rien()
    {
        var d = new Deroulement(OuvertureDossier.Clic, TimeSpan.FromSeconds(1));

        d.Entrer(A(0));
        d.Avancer(A(5));
        Assert.Equal(EtatDeroulement.Ferme, d.Etat);
        Assert.Null(d.Echeance);

        d.Cliquer();
        d.Sortir(A(6));
        d.Avancer(A(6.3));
        Assert.Equal(EtatDeroulement.Ferme, d.Etat);
    }

    [Fact]
    public void Fermer_coupe_tout_attente_comprise()
    {
        var d = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(1));
        d.Entrer(A(0));

        d.Fermer();

        Assert.Equal(EtatDeroulement.Ferme, d.Etat);
        Assert.Null(d.Echeance);
    }

    [Fact]
    public void Chaque_changement_d_etat_est_annonce_une_fois()
    {
        var d = new Deroulement(OuvertureDossier.Survol, TimeSpan.FromSeconds(1));
        var vus = new List<EtatDeroulement>();
        d.Change += () => vus.Add(d.Etat);

        d.Entrer(A(0));
        d.Entrer(A(0.1));
        d.Avancer(A(1));
        d.Sortir(A(2));
        d.Avancer(A(2.3));

        Assert.Equal([EtatDeroulement.Attente, EtatDeroulement.Ouvert, EtatDeroulement.Ferme], vus);
    }

    [Theory]
    [InlineData("0.1", 100)]
    [InlineData("0.3", 300)]
    [InlineData("0.5", 500)]
    public void Le_reglage_du_delai_donne_sa_duree(string valeur, double millisecondes)
    {
        Assert.Equal(TimeSpan.FromMilliseconds(millisecondes), ReglagesDossier.DureeDelai(valeur));
    }
}
