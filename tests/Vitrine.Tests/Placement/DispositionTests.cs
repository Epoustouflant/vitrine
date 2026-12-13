using Vitrine.Coeur.Placement;

namespace Vitrine.Tests.Placement;

public class DispositionTests
{
    // Trois écrans, en pixels physiques : le principal au milieu (2560 × 1440, 100 %), un 1080p à
    // gauche un peu plus bas (100 %), un 4K à droite (150 %). Barre des tâches de 48 px en bas.
    private static readonly Ecran Gauche = new("\\\\.\\DISPLAY3", new Cadre(-1920, 180, 1920, 1080), new Cadre(-1920, 180, 1920, 1032), 1);
    private static readonly Ecran Principal = new("\\\\.\\DISPLAY1", new Cadre(0, 0, 2560, 1440), new Cadre(0, 0, 2560, 1392), 1, Principal: true);
    private static readonly Ecran Droite = new("\\\\.\\DISPLAY2", new Cadre(2560, 0, 3840, 2160), new Cadre(2560, 0, 3840, 2088), 1.5);
    private static readonly Ecran[] Ecrans = [Gauche, Principal, Droite];

    [Fact]
    public void Un_widget_en_haut_a_droite_s_ancre_au_coin_haut_droit_de_son_ecran()
    {
        var ancrage = Disposition.Ancrer(new Cadre(2296, 24, 240, 120), Ecrans);

        Assert.Equal("\\\\.\\DISPLAY1", ancrage.Ecran);
        Assert.Equal(Coin.HautDroite, ancrage.Coin);
        Assert.Equal(24, ancrage.EcartX);
        Assert.Equal(24, ancrage.EcartY);
    }

    [Fact]
    public void Sur_un_ecran_a_150_pour_cent_l_ecart_est_retenu_en_pixels_logiques()
    {
        // En bas à gauche du 4K : 36 px physiques du bord gauche, 72 du bas de la zone de travail.
        var ancrage = Disposition.Ancrer(new Cadre(2596, 1836, 360, 180), Ecrans);

        Assert.Equal("\\\\.\\DISPLAY2", ancrage.Ecran);
        Assert.Equal(Coin.BasGauche, ancrage.Coin);
        Assert.Equal(24, ancrage.EcartX);
        Assert.Equal(48, ancrage.EcartY);
    }

    [Fact]
    public void A_cheval_sur_deux_ecrans_le_widget_appartient_a_celui_qui_en_porte_le_plus()
    {
        var ancrage = Disposition.Ancrer(new Cadre(-100, 500, 300, 100), Ecrans);

        Assert.Equal("\\\\.\\DISPLAY1", ancrage.Ecran);
        Assert.Equal(Coin.HautGauche, ancrage.Coin);
        Assert.Equal(-100, ancrage.EcartX);
    }

    [Fact]
    public void Le_widget_revient_a_sa_place_quand_rien_n_a_change()
    {
        var cadre = new Cadre(2596, 1836, 360, 180);
        var ancrage = Disposition.Ancrer(cadre, Ecrans);

        Assert.Equal(cadre, Disposition.Recaler(ancrage, 240, 120, Ecrans));
    }

    [Fact]
    public void Sur_un_ecran_agrandi_le_widget_garde_son_coin()
    {
        var ancrage = Disposition.Ancrer(new Cadre(2296, 1248, 240, 120), Ecrans); // bas droit, à 24 px
        var plusGrand = Principal with { Zone = new Cadre(0, 0, 3840, 2160), Travail = new Cadre(0, 0, 3840, 2112) };

        Assert.Equal(new Cadre(3576, 1968, 240, 120), Disposition.Recaler(ancrage, 240, 120, [Gauche, plusGrand, Droite]));
    }

    [Fact]
    public void Quand_l_echelle_de_l_ecran_change_ecart_et_taille_suivent()
    {
        var ancrage = Disposition.Ancrer(new Cadre(24, 24, 240, 120), Ecrans);
        var a125 = Principal with { Echelle = 1.25 };

        Assert.Equal(new Cadre(30, 30, 300, 150), Disposition.Recaler(ancrage, 240, 120, [Gauche, a125, Droite]));
    }

    [Fact]
    public void Ecran_debranche_le_widget_passe_sur_le_principal_au_meme_coin()
    {
        var ancrage = Disposition.Ancrer(new Cadre(-1896, 1068, 240, 120), Ecrans); // bas gauche de l'écran de gauche

        Assert.Equal(new Cadre(24, 1248, 240, 120), Disposition.Recaler(ancrage, 240, 120, [Principal, Droite]));
    }

    [Fact]
    public void Ecran_renumerote_par_Windows_il_est_retrouve_par_sa_zone()
    {
        var ancrage = Disposition.Ancrer(new Cadre(-1896, 204, 240, 120), Ecrans);
        Ecran[] renumerotes =
        [
            Gauche with { Nom = "\\\\.\\DISPLAY2" },
            Principal,
            Droite with { Nom = "\\\\.\\DISPLAY3" },
        ];

        Assert.Equal(new Cadre(-1896, 204, 240, 120), Disposition.Recaler(ancrage, 240, 120, renumerotes));
    }

    [Fact]
    public void Un_ecran_qui_change_de_definition_est_retrouve_par_son_nom()
    {
        var ancrage = Disposition.Ancrer(new Cadre(-1896, 204, 240, 120), Ecrans);
        var gaucheReduit = Gauche with { Zone = new Cadre(-1280, 180, 1280, 720), Travail = new Cadre(-1280, 180, 1280, 672) };

        Assert.Equal(new Cadre(-1256, 204, 240, 120), Disposition.Recaler(ancrage, 240, 120, [gaucheReduit, Principal, Droite]));
    }

    [Fact]
    public void Le_widget_recale_reste_entier_dans_la_zone_de_travail()
    {
        // Posé à 1000 px du bord sur un grand écran, recalé sur un petit : il bute contre le bord opposé.
        var ancrage = Disposition.Ancrer(new Cadre(1000, 24, 240, 120), Ecrans);
        var petit = Principal with { Zone = new Cadre(0, 0, 1024, 768), Travail = new Cadre(0, 0, 1024, 720) };

        Assert.Equal(new Cadre(784, 24, 240, 120), Disposition.Recaler(ancrage, 240, 120, [petit]));
    }

    [Fact]
    public void Sans_ancrage_le_widget_va_en_haut_a_droite_du_principal()
    {
        Assert.Equal(new Cadre(2296, 24, 240, 120), Disposition.Recaler(null, 240, 120, Ecrans));
    }
}
