using Vitrine.Coeur;

namespace Vitrine.Tests;

public class SuiviMiseAJourTests
{
    private static readonly Version Actuelle = new(0, 1, 4);
    private static readonly VersionPubliee V7 = new(new Version(0, 1, 7), 42, 100, null);

    [Fact]
    public void Au_depart_le_menu_propose_de_rechercher_et_montre_la_version()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        Assert.Equal(new ElementMenu("Rechercher une mise à jour (0.1.4)", true), suivi.Menu);
    }

    [Fact]
    public void Pendant_la_recherche_le_menu_est_grise_et_une_seconde_recherche_refusee()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        Assert.True(suivi.CommencerRecherche());
        Assert.Equal(new ElementMenu("Recherche d'une mise à jour…", false), suivi.Menu);
        Assert.False(suivi.CommencerRecherche());
    }

    [Fact]
    public void Version_trouvee_seule_annoncee_une_fois_puis_proposee_au_menu()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        suivi.CommencerRecherche();
        var bulle = suivi.FinirRecherche(new Verification(V7, null), manuelle: false);

        Assert.Equal("Vitrine 0.1.7 disponible", bulle?.Titre);
        Assert.False(bulle!.Alerte);
        Assert.Equal(new ElementMenu("Installer la version 0.1.7", true), suivi.Menu);

        suivi.CommencerRecherche();
        Assert.Null(suivi.FinirRecherche(new Verification(V7, null), manuelle: false));
    }

    [Fact]
    public void Echec_d_une_recherche_automatique_silencieux_mais_explique_si_demandee()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        suivi.CommencerRecherche();
        Assert.Null(suivi.FinirRecherche(new Verification(null, "GitHub injoignable : vérifie la connexion"), manuelle: false));

        suivi.CommencerRecherche();
        var bulle = suivi.FinirRecherche(new Verification(null, "GitHub injoignable : vérifie la connexion"), manuelle: true);
        Assert.Equal(new Bulle("Mise à jour impossible", "GitHub injoignable : vérifie la connexion", true), bulle);
        Assert.Equal(new ElementMenu("Rechercher une mise à jour (0.1.4)", true), suivi.Menu);
    }

    [Fact]
    public void Recherche_demandee_sans_nouveaute_dit_a_jour()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        suivi.CommencerRecherche();
        Assert.Equal(new Bulle("Vitrine est à jour", "Version 0.1.4", false),
            suivi.FinirRecherche(new Verification(null, null), manuelle: true));
        Assert.Null(suivi.Disponible);
    }

    [Fact]
    public void Installation_seulement_avec_une_version_connue_et_menu_grise_pendant()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        Assert.Null(suivi.CommencerInstallation());

        suivi.CommencerRecherche();
        suivi.FinirRecherche(new Verification(V7, null), manuelle: false);
        Assert.Equal(V7, suivi.CommencerInstallation());
        Assert.Equal(new ElementMenu("Téléchargement de la 0.1.7…", false), suivi.Menu);
        Assert.False(suivi.CommencerRecherche());
    }

    [Fact]
    public void Installation_ratee_expliquee_et_version_toujours_proposee()
    {
        var suivi = new SuiviMiseAJour(Actuelle);
        suivi.CommencerRecherche();
        suivi.FinirRecherche(new Verification(V7, null), manuelle: false);
        suivi.CommencerInstallation();

        var bulle = suivi.EchecInstallation("Téléchargement abîmé : réessaie");

        Assert.Equal(new Bulle("Mise à jour impossible", "Téléchargement abîmé : réessaie", true), bulle);
        Assert.Equal(new ElementMenu("Installer la version 0.1.7", true), suivi.Menu);
    }

    [Theory]
    [InlineData(0, 1, 12, -1, "0.1.12")]
    [InlineData(0, 1, 12, 5, "0.1.12")]
    [InlineData(0, 1, -1, -1, "0.1.0")]
    public void Version_de_l_exe_sur_trois_chiffres(int majeure, int mineure, int build, int revision, string attendu)
    {
        var v = build < 0 ? new Version(majeure, mineure) : revision < 0 ? new Version(majeure, mineure, build)
            : new Version(majeure, mineure, build, revision);
        Assert.Equal(attendu, MiseAJour.SurTroisChiffres(v).ToString());
    }
}
