using Vitrine.Coeur;

namespace Vitrine.Tests;

public class ReglagesTests
{
    [Fact]
    public void Sans_fichier_ce_sont_les_reglages_par_defaut()
    {
        using var d = new DossierTemporaire();
        var r = new MagasinReglages(d.Chemins.Reglages).Charger();
        Assert.True(r.DemarrerAvecWindows);
        Assert.Empty(r.Widgets);
    }

    [Fact]
    public void Ce_qui_est_enregistre_se_relit()
    {
        using var d = new DossierTemporaire();
        var magasin = new MagasinReglages(d.Chemins.Reglages);
        magasin.Charger();
        magasin.Actuels.DemarrerAvecWindows = false;
        magasin.Widget("spotlight").Allume = true;
        magasin.Enregistrer();

        var relu = new MagasinReglages(d.Chemins.Reglages).Charger();

        Assert.False(relu.DemarrerAvecWindows);
        Assert.True(relu.Widgets["spotlight"].Allume);
        Assert.False(File.Exists(d.Chemins.Reglages + ".tmp"));
    }

    [Fact]
    public void Un_fichier_illisible_est_mis_de_cote_pas_ecrase()
    {
        using var d = new DossierTemporaire();
        File.WriteAllText(d.Chemins.Reglages, "{ pas du json");
        var journal = new Journal(d.Chemins.Journal);
        var magasin = new MagasinReglages(d.Chemins.Reglages, journal);

        var r = magasin.Charger();
        magasin.Enregistrer();

        Assert.True(r.DemarrerAvecWindows);
        Assert.Equal("{ pas du json", File.ReadAllText(d.Chemins.Reglages + ".illisible"));
        Assert.Contains("illisible", File.ReadAllText(d.Chemins.Journal));
    }

    [Fact]
    public void Un_champ_inconnu_ou_absent_ne_gene_pas()
    {
        using var d = new DossierTemporaire();
        File.WriteAllText(d.Chemins.Reglages, """{ "Futur": 3, "Widgets": { "x": { "Allume": true } } }""");

        var r = new MagasinReglages(d.Chemins.Reglages).Charger();

        Assert.True(r.DemarrerAvecWindows);
        Assert.True(r.Widgets["x"].Allume);
    }
}
