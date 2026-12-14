using Vitrine.Coeur;

namespace Vitrine.Tests;

public class LancementTests
{
    [Fact]
    public void Sans_argument_c_est_la_vraie_vitrine()
    {
        var l = Lancement.Lire([]);
        Assert.False(l.EstEssai);
        Assert.Equal(@"Local\Vitrine", l.NomVerrou);
        Assert.Equal("Vitrine", l.NomDossier);
    }

    [Fact]
    public void Une_instance_d_essai_a_son_verrou_et_son_dossier()
    {
        var l = Lancement.Lire(["--instance", "fil-553"]);
        Assert.True(l.EstEssai);
        Assert.Equal(@"Local\Vitrine-fil-553", l.NomVerrou);
        Assert.Equal("Vitrine-fil-553", l.NomDossier);
    }

    [Theory]
    [InlineData("--instance")]
    [InlineData("--instance", "a/b")]
    [InlineData("--instance", "..")]
    [InlineData("--autre")]
    public void Un_argument_douteux_est_refuse(params string[] arguments) =>
        Assert.Throws<ArgumentException>(() => Lancement.Lire(arguments));
}

public class LancementApresMiseAJourTests
{
    [Fact]
    public void Relancee_apres_une_mise_a_jour_elle_le_sait()
    {
        Assert.False(Lancement.Lire([]).ApresMiseAJour);
        var l = Lancement.Lire(["--instance", "fil-557", "--apres-mise-a-jour"]);
        Assert.True(l.ApresMiseAJour);
        Assert.Equal("fil-557", l.Instance);
    }

    [Fact]
    public void La_relance_garde_l_instance_et_signale_la_mise_a_jour()
    {
        Assert.Equal(["--apres-mise-a-jour"], Lancement.Lire([]).ArgumentsRelance);
        Assert.Equal(["--instance", "fil-557", "--apres-mise-a-jour"],
            Lancement.Lire(["--instance", "fil-557"]).ArgumentsRelance);
    }

    [Fact]
    public void Relancer_une_relance_ne_double_pas_l_argument()
    {
        var l = Lancement.Lire(["--apres-mise-a-jour"]);
        Assert.Equal(["--apres-mise-a-jour"], Lancement.Lire(l.ArgumentsRelance).ArgumentsRelance);
    }
}

public class LancementOuvertureSessionTests
{
    [Fact]
    public void Lancee_par_la_tache_d_ouverture_de_session_elle_le_sait()
    {
        Assert.False(Lancement.Lire([]).OuvertureSession);
        Assert.True(Lancement.Lire(["--ouverture-session"]).OuvertureSession);
    }
}

public class LancementRemettreIconesTests
{
    [Fact]
    public void La_desinstallation_demande_de_remettre_les_icones_du_bureau()
    {
        Assert.False(Lancement.Lire([]).RemettreIcones);
        Assert.True(Lancement.Lire(["--remettre-icones"]).RemettreIcones);
        Assert.Equal("Vitrine", Lancement.Lire(["--remettre-icones"]).NomDossier);
    }
}
