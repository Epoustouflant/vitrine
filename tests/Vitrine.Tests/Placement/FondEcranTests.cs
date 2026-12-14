using Vitrine.Coeur.Placement;

namespace Vitrine.Tests.Placement;

public sealed class FondEcranTests
{
    // L'écran de droite de Léo : vertical, décalé vers le haut.
    private static readonly Cadre Ecran = new(2560, -462, 1440, 2560);
    private static readonly Cadre Bureau = new(-1080, -462, 5080, 2560);

    [Fact]
    public void Etire_l_image_couvre_exactement_l_ecran()
    {
        Assert.Equal(Ecran, FondEcran.Pose(PositionFond.Etire, 1920, 1080, Ecran, Bureau));
    }

    [Fact]
    public void Rempli_l_image_couvre_l_ecran_centree_quitte_a_deborder()
    {
        // 1920 × 1080 sur 1440 × 2560 : agrandie à la hauteur (× 2,37), coupée à gauche et à droite.
        var pose = FondEcran.Pose(PositionFond.Rempli, 1920, 1080, Ecran, Bureau);

        Assert.Equal(2560, pose.Hauteur, 6);
        Assert.Equal(-462, pose.Y, 6);
        Assert.Equal(1920 * 2560 / 1080.0, pose.Largeur, 6);
        Assert.Equal(2560 + 720, pose.X + pose.Largeur / 2, 6);
    }

    [Fact]
    public void Ajuste_l_image_tient_entiere_dans_l_ecran_centree()
    {
        var pose = FondEcran.Pose(PositionFond.Ajuste, 1920, 1080, Ecran, Bureau);

        Assert.Equal(new Cadre(2560, -462 + (2560 - 810) / 2.0, 1440, 810), pose);
    }

    [Fact]
    public void Centre_et_mosaique_gardent_la_taille_de_l_image()
    {
        Assert.Equal(new Cadre(2560 + 220, -462 + 780, 1000, 1000), FondEcran.Pose(PositionFond.Centre, 1000, 1000, Ecran, Bureau));
        Assert.Equal(new Cadre(2560, -462, 1000, 1000), FondEcran.Pose(PositionFond.Mosaique, 1000, 1000, Ecran, Bureau));
    }

    [Fact]
    public void Etendu_l_image_remplit_tout_le_bureau()
    {
        var pose = FondEcran.Pose(PositionFond.Etendu, 5080, 2560, Ecran, Bureau);

        Assert.Equal(Bureau, pose);
    }
}
