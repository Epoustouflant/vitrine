using Vitrine.Coeur.Dossiers;

namespace Vitrine.Tests.Dossiers;

public class IconesSystemeTests
{
    private const string Corbeille = "::{645FF040-5081-101B-9F08-00AA002F954E}";
    private const string CePc = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";

    [Fact]
    public void Sans_reglage_de_Windows_seule_la_Corbeille_est_sur_le_bureau()
    {
        Assert.Equal([Corbeille], IconesSysteme.Montrees(_ => null));
    }

    [Fact]
    public void Les_icones_suivent_le_reglage_Icones_du_bureau_de_Windows()
    {
        var masquage = new Dictionary<string, int>
        {
            ["{645FF040-5081-101B-9F08-00AA002F954E}"] = 1,
            ["{20D04FE0-3AEA-1069-A2D8-08002B30309D}"] = 0,
        };

        Assert.Equal([CePc], IconesSysteme.Montrees(c => masquage.TryGetValue(c, out var v) ? v : null));
    }

    [Fact]
    public void Une_icone_systeme_a_son_nom_et_se_reconnait_a_son_chemin()
    {
        Assert.Equal("Corbeille", Rangement.NomAffiche(Corbeille));
        Assert.Equal("Ce PC", Rangement.NomAffiche(CePc));
        Assert.True(IconesSysteme.Est(Corbeille));
        Assert.False(IconesSysteme.Est(@"C:\Users\leoml\Desktop\Anki.lnk"));
    }

    [Fact]
    public void La_Corbeille_se_range_comme_une_autre_icone()
    {
        var r = new Rangement(new EtatDossiers());
        r.Accorder([Corbeille, @"C:\Users\leoml\Desktop\Anki.lnk"]);
        var outils = r.Creer("Outils");

        r.Deplacer(Corbeille, outils.Id);
        r.Accorder([Corbeille, @"C:\Users\leoml\Desktop\Anki.lnk"]);

        Assert.Equal([Corbeille], outils.Elements);
    }
}
