using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

public sealed class ContexteWidgetTests : IDisposable
{
    private readonly DossierTemporaire _dossier = new();
    private readonly MagasinReglages _magasin;
    private readonly ServicesFactices _services;
    private readonly GestionnaireWidgets _gestionnaire;
    private readonly WidgetFactice _widget = new();

    public ContexteWidgetTests()
    {
        _magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        _magasin.Charger();
        _services = new ServicesFactices(new Journal(_dossier.Chemins.Journal));
        _gestionnaire = new GestionnaireWidgets([_widget], _magasin, _services);
        _gestionnaire.Allumer(_widget.Id);
    }

    public void Dispose() => _dossier.Dispose();

    private ContexteWidget Contexte => _widget.Contexte!;

    public sealed class Options
    {
        public string Source { get; set; } = "Everything";
        public int Taille { get; set; } = 2;
    }

    [Fact]
    public void Sans_options_le_widget_recoit_ses_valeurs_par_defaut()
    {
        var o = Contexte.Lire<Options>();
        Assert.Equal("Everything", o.Source);
        Assert.Equal(2, o.Taille);
    }

    [Fact]
    public void Les_options_survivent_a_un_relancement()
    {
        Contexte.Enregistrer(new Options { Taille = 3 });

        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        var autre = new WidgetFactice();
        new GestionnaireWidgets([autre], magasin, _services).Demarrer();

        Assert.Equal(3, autre.Contexte!.Lire<Options>().Taille);
    }

    [Fact]
    public void Des_options_illisibles_donnent_les_valeurs_par_defaut()
    {
        _magasin.Widget(_widget.Id).Options = new System.Text.Json.Nodes.JsonObject { ["Taille"] = "beaucoup" };
        Assert.Equal(2, Contexte.Lire<Options>().Taille);
    }

    [Fact]
    public void Les_ressources_sont_liberees_dans_l_ordre_inverse()
    {
        var ordre = new List<string>();
        Contexte.AlExtinction(() => ordre.Add("premiere"));
        Contexte.AlExtinction(() => ordre.Add("seconde"));

        _gestionnaire.Eteindre(_widget.Id);

        Assert.Equal(["seconde", "premiere"], ordre);
    }

    [Fact]
    public void Une_liberation_qui_plante_n_empeche_pas_les_autres()
    {
        var r = Contexte.Garder(new Ressource());
        Contexte.AlExtinction(() => throw new InvalidOperationException("boum"));

        _gestionnaire.Eteindre(_widget.Id);

        Assert.True(r.Liberee);
        Assert.Contains("boum", File.ReadAllText(_dossier.Chemins.Journal));
    }

    [Fact]
    public void Une_ressource_confiee_apres_l_extinction_est_liberee_aussitot()
    {
        var contexte = Contexte;
        _gestionnaire.Eteindre(_widget.Id);

        var tardive = contexte.Garder(new Ressource());

        Assert.True(tardive.Liberee);
    }

    [Fact]
    public void Un_raccourci_deja_pris_ailleurs_est_refuse_et_note()
    {
        var r = Raccourci.Lire("Ctrl+Alt+V");
        _services.PrisAilleurs.Add(r);

        Assert.False(Contexte.Raccourci(r, () => { }));
        Assert.Contains("Ctrl+Alt+V déjà pris", File.ReadAllText(_dossier.Chemins.Journal));
    }
}
