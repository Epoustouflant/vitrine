using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

public abstract class WidgetAbstrait : IWidget
{
    public string Id => "abstrait";
    public string Nom => "Abstrait";
    public void Allumer(ContexteWidget contexte) { }
    public void Eteindre() { }
}

public class WidgetSansConstructeurVide(string id) : IWidget
{
    public string Id => id;
    public string Nom => "Sans constructeur";
    public void Allumer(ContexteWidget contexte) { }
    public void Eteindre() { }
}

public class DecouverteWidgetsTests
{
    [Fact]
    public void Trouve_les_widgets_concrets_et_instanciables_d_un_assemblage()
    {
        var trouves = DecouverteWidgets.Trouver(typeof(DecouverteWidgetsTests).Assembly);

        var w = Assert.Single(trouves);
        Assert.IsType<WidgetFactice>(w);
    }
}
