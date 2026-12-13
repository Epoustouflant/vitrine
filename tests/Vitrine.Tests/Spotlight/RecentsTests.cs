using Vitrine.Coeur;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Spotlight;

namespace Vitrine.Tests.Spotlight;

public sealed class RecentsTests
{
    private static readonly DateTime Maintenant = new(2026, 12, 13, 16, 42, 0);

    private static Resultat Fichier(string nom) =>
        new("everything", "Fichiers", Genre.Fichier, nom, @"D:\Docs", $@"D:\Docs\{nom}", "12 Ko");

    [Fact]
    public void Le_dernier_ouvert_passe_en_tete_sans_doublon()
    {
        var recents = new Recents();
        recents.Noter(Fichier("a.pdf"), Maintenant.AddHours(-3));
        recents.Noter(Fichier("b.pdf"), Maintenant.AddHours(-2));
        recents.Noter(Fichier("a.pdf"), Maintenant.AddHours(-1));

        Assert.Equal(["a.pdf", "b.pdf"], recents.Liste.Select(r => r.Resultat.Titre));
    }

    [Fact]
    public void Seuls_les_plus_recents_sont_gardes()
    {
        var recents = new Recents(max: 3);
        foreach (var nom in new[] { "1", "2", "3", "4" }) recents.Noter(Fichier(nom), Maintenant);

        Assert.Equal(["4", "3", "2"], recents.Liste.Select(r => r.Resultat.Titre));
    }

    [Fact]
    public void Affiches_ils_disent_quand_ils_ont_ete_ouverts()
    {
        var recents = new Recents();
        recents.Noter(Fichier("hier.pdf"), Maintenant.AddDays(-1));
        recents.Noter(Fichier("tout-a-l-heure.pdf"), Maintenant.AddHours(-2));

        var affiches = recents.AAfficher(Maintenant);

        Assert.Equal(["il y a 2 h", "hier"], affiches.Select(r => r.Info));
        Assert.All(affiches, r => Assert.Equal(Recents.Groupe, r.Groupe));
    }

    [Fact]
    public void Ils_survivent_a_un_relancement_dans_les_options_du_widget()
    {
        using var dossier = new DossierTemporaire();
        var magasin = new MagasinReglages(dossier.Chemins.Reglages);
        var services = new ServicesFactices(new Journal(dossier.Chemins.Journal));
        var widget = new WidgetFactice("spotlight", "Spotlight");
        new GestionnaireWidgets([widget], magasin, services).Allumer("spotlight");

        var recents = new Recents();
        recents.Noter(Fichier("a.pdf"), Maintenant);
        widget.Contexte!.Enregistrer(new OptionsSpotlight { Recents = recents.Liste.ToList() });

        var relu = new MagasinReglages(dossier.Chemins.Reglages);
        relu.Charger();
        var autre = new WidgetFactice("spotlight", "Spotlight");
        new GestionnaireWidgets([autre], relu, services).Demarrer();
        var options = autre.Contexte!.Lire<OptionsSpotlight>();

        Assert.Equal(recents.Liste, new Recents(options.Recents).Liste);
        Assert.Equal("Alt+Espace", options.Raccourci);
    }
}

public sealed class TaillesBarreTests
{
    [Fact]
    public void La_barre_est_moyenne_par_defaut_et_les_tailles_croissent()
    {
        Assert.Equal(TailleBarre.Moyenne, ReglagesSpotlight.TailleDe(ReglagesSpotlight.Taille.Defaut));
        Assert.True(TaillesBarre.Facteur(TailleBarre.Petite) < TaillesBarre.Facteur(TailleBarre.Moyenne));
        Assert.True(TaillesBarre.Facteur(TailleBarre.Moyenne) < TaillesBarre.Facteur(TailleBarre.Grande));
    }

    [Fact]
    public void Chaque_option_du_reglage_Taille_donne_une_taille_de_barre()
    {
        Assert.Equal([TailleBarre.Petite, TailleBarre.Moyenne, TailleBarre.Grande],
            ReglagesSpotlight.Taille.Options.Select(o => ReglagesSpotlight.TailleDe(o.Valeur)));
    }
}
