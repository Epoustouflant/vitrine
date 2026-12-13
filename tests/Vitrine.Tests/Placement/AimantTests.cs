using Vitrine.Coeur.Placement;

namespace Vitrine.Tests.Placement;

public class AimantTests
{
    private static readonly Ecran Principal = new("\\\\.\\DISPLAY1", new Cadre(0, 0, 2560, 1440), new Cadre(0, 0, 2560, 1392), 1, Principal: true);
    private static readonly Ecran A150 = new("\\\\.\\DISPLAY2", new Cadre(2560, 0, 3840, 2160), new Cadre(2560, 0, 3840, 2088), 1.5);

    [Fact]
    public void Pres_du_bord_gauche_le_widget_saute_a_24_px_avec_guide_et_cote()
    {
        var a = Disposition.Aimanter(new Cadre(10, 500, 240, 120), Principal, [], actif: true);

        Assert.Equal(new Cadre(24, 500, 240, 120), a.Cadre);
        Assert.Equal(new Trait(24, 0, 24, 1392), Assert.Single(a.Guides));
        Assert.Equal(new Cote(new Trait(0, 560, 24, 560), 24), Assert.Single(a.Cotes));
    }

    [Fact]
    public void Dans_le_coin_bas_droit_il_s_aimante_sur_les_deux_axes()
    {
        var a = Disposition.Aimanter(new Cadre(2310, 1260, 240, 120), Principal, [], actif: true);

        Assert.Equal(new Cadre(2296, 1248, 240, 120), a.Cadre);
        Assert.Equal(2, a.Guides.Count);
        Assert.Equal(2, a.Cotes.Count);
    }

    [Fact]
    public void Loin_des_bords_il_reste_ou_on_le_lache()
    {
        var a = Disposition.Aimanter(new Cadre(800, 500, 240, 120), Principal, [], actif: true);

        Assert.Equal(new Cadre(800, 500, 240, 120), a.Cadre);
        Assert.Empty(a.Guides);
        Assert.Empty(a.Cotes);
    }

    [Fact]
    public void Avec_Maj_l_aimant_est_coupe_mais_le_widget_reste_dans_l_ecran()
    {
        Assert.Equal(new Cadre(10, 500, 240, 120), Disposition.Aimanter(new Cadre(10, 500, 240, 120), Principal, [], actif: false).Cadre);
        Assert.Equal(new Cadre(0, 1272, 240, 120), Disposition.Aimanter(new Cadre(-50, 1300, 240, 120), Principal, [], actif: false).Cadre);
    }

    [Fact]
    public void Sous_un_voisin_il_s_aligne_sur_lui_a_24_px()
    {
        var voisin = new Cadre(2296, 24, 240, 120); // bas à 144
        var a = Disposition.Aimanter(new Cadre(2290, 175, 240, 100), Principal, [voisin], actif: true);

        Assert.Equal(new Cadre(2296, 168, 240, 100), a.Cadre);
        Assert.Contains(new Cote(new Trait(2416, 144, 2416, 168), 24), a.Cotes);
    }

    [Fact]
    public void A_cote_d_un_voisin_il_s_aligne_sur_son_haut()
    {
        var voisin = new Cadre(1000, 400, 240, 120);
        var a = Disposition.Aimanter(new Cadre(1280, 405, 200, 100), Principal, [voisin], actif: true);

        Assert.Equal(new Cadre(1264, 400, 200, 100), a.Cadre);
        Assert.Contains(new Trait(1000, 400, 1464, 400), a.Guides);
    }

    [Fact]
    public void Un_voisin_qui_le_pousserait_hors_de_l_ecran_n_aimante_pas()
    {
        var voisin = new Cadre(2296, 600, 240, 120);
        var a = Disposition.Aimanter(new Cadre(2300, 600, 240, 120), Principal, [voisin], actif: true);

        Assert.Equal(2296, a.Cadre.X); // le bord droit, pas « à droite du voisin »
    }

    [Fact]
    public void A_150_pour_cent_la_marge_fait_36_px_physiques()
    {
        var a = Disposition.Aimanter(new Cadre(2580, 30, 360, 180), A150, [], actif: true);

        Assert.Equal(new Cadre(2596, 36, 360, 180), a.Cadre);
        Assert.All(a.Cotes, c => Assert.Equal(24, c.Valeur));
    }

    [Fact]
    public void Pres_du_milieu_de_l_ecran_il_se_centre_avec_l_axe_en_guide()
    {
        var a = Disposition.Aimanter(new Cadre(1150, 400, 240, 120), Principal, [], actif: true);

        Assert.Equal(new Cadre(1160, 400, 240, 120), a.Cadre);
        Assert.Equal(new Trait(1280, 0, 1280, 1392), Assert.Single(a.Guides));
        Assert.Empty(a.Cotes);
    }

    [Fact]
    public void Sous_un_voisin_il_se_centre_sur_son_axe()
    {
        var voisin = new Cadre(1000, 400, 240, 120); // axe à 1120
        var a = Disposition.Aimanter(new Cadre(1015, 800, 200, 100), Principal, [voisin], actif: true);

        Assert.Equal(new Cadre(1020, 800, 200, 100), a.Cadre);
        Assert.Equal(new Trait(1120, 400, 1120, 900), Assert.Single(a.Guides));
    }

    [Fact]
    public void A_cote_d_un_voisin_il_se_centre_sur_son_axe_horizontal()
    {
        var voisin = new Cadre(400, 300, 240, 200); // axe à 400
        var a = Disposition.Aimanter(new Cadre(900, 345, 200, 100), Principal, [voisin], actif: true);

        Assert.Equal(new Cadre(900, 350, 200, 100), a.Cadre);
        Assert.Equal(new Trait(400, 400, 1100, 400), Assert.Single(a.Guides));
    }
}
