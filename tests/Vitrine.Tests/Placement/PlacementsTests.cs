using Vitrine.Coeur;
using Vitrine.Coeur.Placement;

namespace Vitrine.Tests.Placement;

public class PlacementsTests : IDisposable
{
    private static readonly Ecran Principal = new("\\\\.\\DISPLAY1", new Cadre(0, 0, 2560, 1440), new Cadre(0, 0, 2560, 1392), 1, Principal: true);
    private static readonly Ecran[] Ecrans = [Principal];
    private readonly DossierTemporaire _dossier = new();

    public void Dispose() => _dossier.Dispose();

    private Placements Ouvrir()
    {
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        return new Placements(magasin);
    }

    [Fact]
    public void Un_widget_pose_retrouve_sa_place_au_lancement_suivant()
    {
        Ouvrir().Poser("essai", new Cadre(24, 1248, 240, 120), Ecrans);

        Assert.Equal(new Cadre(24, 1248, 240, 120), Ouvrir().CadreDe("essai", 240, 120, Ecrans));
    }

    [Fact]
    public void Agrandi_il_grandit_depuis_son_coin()
    {
        var placements = Ouvrir();
        placements.Poser("essai", new Cadre(2296, 1248, 240, 120), Ecrans); // bas droit

        placements.ChoisirTaille("essai", Taille.Grand);

        Assert.Equal(new Cadre(2236, 1218, 300, 150), Ouvrir().CadreDe("essai", 240, 120, Ecrans));
    }

    [Fact]
    public void Petit_il_fait_les_quatre_cinquiemes()
    {
        var placements = Ouvrir();
        placements.Poser("essai", new Cadre(24, 24, 240, 120), Ecrans);
        placements.ChoisirTaille("essai", Taille.Petit);

        Assert.Equal(new Cadre(24, 24, 192, 96), placements.CadreDe("essai", 240, 120, Ecrans));
    }

    [Fact]
    public void Poser_un_widget_agrandi_retient_l_ecart_de_son_cadre_reel()
    {
        var placements = Ouvrir();
        placements.ChoisirTaille("essai", Taille.Grand);

        placements.Poser("essai", new Cadre(2236, 1218, 300, 150), Ecrans);

        Assert.Equal(new Cadre(2236, 1218, 300, 150), Ouvrir().CadreDe("essai", 240, 120, Ecrans));
    }

    [Fact]
    public void Toujours_devant_est_retenu()
    {
        Ouvrir().ChoisirDevant("essai", true);

        Assert.True(Ouvrir().De("essai").ToujoursDevant);
        Assert.False(Ouvrir().De("autre").ToujoursDevant);
    }

    [Fact]
    public void Le_placement_ne_touche_ni_l_etat_ni_les_options_du_widget()
    {
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        magasin.Widget("essai").Allume = true;
        magasin.Widget("essai").Options = new System.Text.Json.Nodes.JsonObject { ["ville"] = "Lyon" };
        magasin.Enregistrer();

        Ouvrir().Poser("essai", new Cadre(24, 24, 240, 120), Ecrans);

        var relu = new MagasinReglages(_dossier.Chemins.Reglages);
        relu.Charger();
        Assert.True(relu.Widget("essai").Allume);
        Assert.Equal("Lyon", (string?)relu.Widget("essai").Options!["ville"]);
    }
}
