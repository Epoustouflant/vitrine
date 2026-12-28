using Vitrine.Coeur.Placement;

namespace Vitrine.Tests.Placement;

public class RangBureauTests
{
    private static FenetreEmpilee App(nint h) => new(h, GenreFenetre.Ordinaire);
    private static FenetreEmpilee Widget(nint h) => new(h, GenreFenetre.Widget);
    private static readonly FenetreEmpilee Bureau = new(99, GenreFenetre.Bureau);

    [Fact]
    public void Un_widget_sous_les_fenetres_est_a_sa_place()
    {
        FenetreEmpilee[] pile = [App(1), App(2), Widget(10), Widget(11), Bureau];
        Assert.False(RangBureau.PasseDevant(10, pile));
        Assert.False(RangBureau.PasseDevant(11, pile));
    }

    [Fact]
    public void Au_reveil_les_widgets_remontes_repassent_sous_la_plus_basse_des_fenetres()
    {
        FenetreEmpilee[] pile = [Widget(10), Widget(11), App(1), App(2), Bureau];
        Assert.True(RangBureau.PasseDevant(10, pile));
        Assert.True(RangBureau.PasseDevant(11, pile));
        Assert.Equal(2, RangBureau.PlusBasseOrdinaire(pile));
    }

    [Fact]
    public void Un_widget_coince_entre_deux_fenetres_est_mal_range()
    {
        FenetreEmpilee[] pile = [App(1), Widget(10), App(2), Widget(11), Bureau];
        Assert.True(RangBureau.PasseDevant(10, pile));
        Assert.False(RangBureau.PasseDevant(11, pile));
    }

    [Fact]
    public void Apres_Win_D_le_bureau_est_devant_et_les_widgets_restent_visibles()
    {
        FenetreEmpilee[] pile = [Widget(10), Bureau, App(1), App(2)];
        Assert.False(RangBureau.PasseDevant(10, pile));
        Assert.Equal(0, RangBureau.PlusBasseOrdinaire(pile));
    }

    [Fact]
    public void Un_widget_absent_de_la_pile_n_est_pas_a_ranger() =>
        Assert.False(RangBureau.PasseDevant(10, [App(1), Bureau]));
}
