using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

public sealed class GestionnaireWidgetsTests : IDisposable
{
    private readonly DossierTemporaire _dossier = new();
    private readonly MagasinReglages _magasin;
    private readonly ServicesFactices _services;

    public GestionnaireWidgetsTests()
    {
        _magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        _magasin.Charger();
        _services = new ServicesFactices(new Journal(_dossier.Chemins.Journal));
    }

    public void Dispose() => _dossier.Dispose();

    private GestionnaireWidgets Gestionnaire(params IWidget[] widgets) => new(widgets, _magasin, _services);

    [Fact]
    public void Au_premier_lancement_seuls_les_widgets_allumes_par_defaut_s_allument()
    {
        var oui = new WidgetFactice("oui", "Oui", allumeParDefaut: true);
        var non = new WidgetFactice("non", "Non");

        Gestionnaire(oui, non).Demarrer();

        Assert.Equal(1, oui.Allumages);
        Assert.Equal(0, non.Allumages);
    }

    [Fact]
    public void Au_lancement_les_widgets_affiches_en_premier_s_allument_avant_les_autres()
    {
        var dossiers = new WidgetFactice("dossiers", "Dossiers", allumeParDefaut: true) { AfficheEnPremier = true };
        var meteo = new WidgetFactice("meteo", "Météo", allumeParDefaut: true);
        var g = Gestionnaire(meteo, dossiers);

        g.DemarrerPremiers();
        Assert.Equal((1, 0), (dossiers.Allumages, meteo.Allumages));

        g.DemarrerSuivants();
        Assert.Equal((1, 1), (dossiers.Allumages, meteo.Allumages));
    }

    [Fact]
    public void Un_widget_allume_par_defaut_qui_enregistre_ses_options_reste_allume_au_lancement_suivant()
    {
        var w = new WidgetFactice("w", "W", allumeParDefaut: true);
        Gestionnaire(w).Demarrer();
        w.Contexte!.Enregistrer(new { Recents = 1 });

        var relu = new MagasinReglages(_dossier.Chemins.Reglages);
        relu.Charger();
        var relance = new WidgetFactice("w", "W", allumeParDefaut: true);
        new GestionnaireWidgets([relance], relu, _services).Demarrer();

        Assert.Equal(1, relance.Allumages);
    }

    [Fact]
    public void Le_choix_de_l_utilisateur_l_emporte_sur_le_defaut_au_lancement_suivant()
    {
        var w = new WidgetFactice("w", "W", allumeParDefaut: true);
        Gestionnaire(w).Eteindre("w");

        var relance = new WidgetFactice("w", "W", allumeParDefaut: true);
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        new GestionnaireWidgets([relance], magasin, _services).Demarrer();

        Assert.Equal(0, relance.Allumages);
    }

    [Fact]
    public void Eteint_un_widget_ne_garde_rien()
    {
        var w = new WidgetFactice { RaccourciVoulu = Raccourci.Lire("Alt+Espace") };
        var g = Gestionnaire(w);
        g.Allumer(w.Id);
        Assert.Single(_services.Pris);

        g.Eteindre(w.Id);

        Assert.Equal(1, w.Extinctions);
        Assert.True(w.Fenetre!.Liberee);
        Assert.Empty(_services.Pris);
        Assert.True(w.Contexte!.Libere);
        Assert.False(g.EstAllume(w.Id));
    }

    [Fact]
    public void Allumer_deux_fois_ne_lance_qu_une_fois()
    {
        var w = new WidgetFactice();
        var g = Gestionnaire(w);
        g.Allumer(w.Id);
        g.Allumer(w.Id);
        Assert.Equal(1, w.Allumages);
    }

    [Fact]
    public void Eteindre_un_widget_deja_eteint_ne_l_appelle_pas()
    {
        var w = new WidgetFactice();
        Gestionnaire(w).Eteindre(w.Id);
        Assert.Equal(0, w.Extinctions);
    }

    [Fact]
    public void Un_widget_qui_echoue_a_l_allumage_est_libere_et_reste_eteint()
    {
        var w = new WidgetFactice { EchoueALAllumage = true };
        var g = Gestionnaire(w);

        Assert.False(g.Allumer(w.Id));

        Assert.False(g.EstAllume(w.Id));
        Assert.True(w.Fenetre!.Liberee);
        Assert.Contains("panne d'essai", File.ReadAllText(_dossier.Chemins.Journal));
        Assert.False(new MagasinReglages(_dossier.Chemins.Reglages).Charger().Widgets.ContainsKey(w.Id));
    }

    [Fact]
    public void Le_choix_est_ecrit_dans_les_reglages()
    {
        var w = new WidgetFactice();
        var g = Gestionnaire(w);
        g.Allumer(w.Id);
        Assert.True(new MagasinReglages(_dossier.Chemins.Reglages).Charger().Widgets[w.Id].Allume);
        g.Eteindre(w.Id);
        Assert.False(new MagasinReglages(_dossier.Chemins.Reglages).Charger().Widgets[w.Id].Allume);
    }

    [Fact]
    public void A_la_fermeture_tout_s_eteint_sans_changer_les_reglages()
    {
        var a = new WidgetFactice("a", "A");
        var b = new WidgetFactice("b", "B");
        var g = Gestionnaire(a, b);
        g.Allumer("a");
        g.Allumer("b");

        g.ToutEteindre();

        Assert.Equal(1, a.Extinctions);
        Assert.Equal(1, b.Extinctions);
        var relu = new MagasinReglages(_dossier.Chemins.Reglages).Charger();
        Assert.True(relu.Widgets["a"].Allume);
        Assert.True(relu.Widgets["b"].Allume);
    }

    [Fact]
    public void Previent_quand_un_widget_change()
    {
        var w = new WidgetFactice();
        var g = Gestionnaire(w);
        var changes = new List<bool>();
        g.Change += x => changes.Add(g.EstAllume(x.Id));

        g.Allumer(w.Id);
        g.Eteindre(w.Id);

        Assert.Equal([true, false], changes);
    }

    [Fact]
    public void Deux_widgets_au_meme_identifiant_sont_refuses() =>
        Assert.Throws<ArgumentException>(() => Gestionnaire(new WidgetFactice("x", "A"), new WidgetFactice("x", "B")));

    [Fact]
    public void Un_widget_inconnu_est_refuse() =>
        Assert.Throws<ArgumentException>(() => Gestionnaire().Allumer("absent"));
}
