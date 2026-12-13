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
