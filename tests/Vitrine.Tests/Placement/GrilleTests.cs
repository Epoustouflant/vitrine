using Vitrine.Coeur.Placement;

namespace Vitrine.Tests.Placement;

public class GrilleTests
{
    private static readonly Ecran Principal = new("\\\\.\\DISPLAY1", new Cadre(0, 0, 2560, 1440), new Cadre(0, 0, 2560, 1392), 1, Principal: true);
    private static readonly Ecran Gauche = new("\\\\.\\DISPLAY2", new Cadre(-1080, -113, 1080, 1920), new Cadre(-1080, -113, 1080, 1872), 1);
    private static readonly Ecran Grand = new("\\\\.\\DISPLAY3", new Cadre(2560, 0, 3840, 2160), new Cadre(2560, 0, 3840, 2088), 1.5);

    [Fact]
    public void Un_dossier_lache_saute_au_cran_de_15_px_le_plus_proche_compte_depuis_le_coin_de_l_ecran()
    {
        var cadre = Disposition.Grille(new Cadre(-1080 + 37, -113 + 23, 152, 118), Gauche, actif: true);

        Assert.Equal(new Cadre(-1080 + 30, -113 + 30, 152, 118), cadre);
    }

    [Fact]
    public void A_150_pour_cent_le_cran_fait_15_px_logiques()
    {
        var cadre = Disposition.Grille(new Cadre(2560 + 50, 30, 228, 177), Grand, actif: true);

        Assert.Equal(new Cadre(2560 + 45, 22.5, 228, 177), cadre);
    }

    [Fact]
    public void Sans_aimant_il_reste_ou_on_le_lache_mais_toujours_dans_l_ecran()
    {
        Assert.Equal(new Cadre(37, 23, 152, 118), Disposition.Grille(new Cadre(37, 23, 152, 118), Principal, actif: false));
        Assert.Equal(new Cadre(2560 - 152, 0, 152, 118), Disposition.Grille(new Cadre(2500, -40, 152, 118), Principal, actif: true));
    }

    [Fact]
    public void Les_dossiers_sans_place_se_rangent_en_lignes_en_haut_a_gauche_du_principal()
    {
        var ecrans = new[] { Gauche, Principal };

        var premier = Disposition.Recaler(Disposition.PlaceEnGrille(0), 152, 118, ecrans);
        var cinquieme = Disposition.Recaler(Disposition.PlaceEnGrille(4), 152, 118, ecrans);

        Assert.Equal(new Cadre(15, 15, 152, 118), premier);
        Assert.Equal(new Cadre(15, 165, 152, 118), cinquieme);
    }
}
