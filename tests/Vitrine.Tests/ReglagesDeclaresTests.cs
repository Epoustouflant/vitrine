using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

public sealed class ReglagesDeclaresTests : IDisposable
{
    private static readonly ReglageInterrupteur Memoire = new("memoire", "Mémoire", Groupes.Affichage, defaut: true);

    private readonly DossierTemporaire _dossier = new();
    private readonly ServicesFactices _services;

    public ReglagesDeclaresTests() => _services = new ServicesFactices(new Journal(_dossier.Chemins.Journal));

    public void Dispose() => _dossier.Dispose();

    private MagasinReglages Magasin()
    {
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        return magasin;
    }

    private GestionnaireWidgets Gestionnaire(params IWidget[] widgets) => new(widgets, Magasin(), _services);

    private static WidgetFactice Widget(params Reglage[] reglages) => new("w", "W") { ReglagesDeclares = reglages };

    [Fact]
    public void Sans_choix_de_l_utilisateur_un_reglage_vaut_son_defaut()
    {
        Assert.True(Gestionnaire(Widget(Memoire)).Valeur("w", Memoire));
    }

    [Fact]
    public void Une_valeur_changee_est_retenue_au_lancement_suivant()
    {
        Gestionnaire(Widget(Memoire)).Changer("w", Memoire, false);

        Assert.False(Gestionnaire(Widget(Memoire)).Valeur("w", Memoire));
    }

    [Fact]
    public void Le_panneau_passe_par_l_editeur_du_widget_et_retrouve_ses_reglages()
    {
        var editeur = Gestionnaire(Widget(Memoire)).EditeurDe("w");

        Assert.Equal("W", editeur.Nom);
        editeur.Changer(Memoire, false);
        Assert.False(Gestionnaire(Widget(Memoire)).Valeur("w", Memoire));
        editeur.ToutParDefaut();
        Assert.True(editeur.Valeur(Memoire));
    }

    private static readonly ReglageNombre Largeur = new("largeur", "Largeur", Groupes.Taille, defaut: 640, min: 480, max: 960, pas: 20, unite: "px");
    private static readonly ReglageChoix Style = new("style", "Style", Groupes.Design,
        [new Option("verre", "Verre"), new Option("plein", "Plein")], defaut: "verre");
    private static readonly ReglageCouleur Accent = new("accent", "Accent", Groupes.Couleur, defaut: "#d6b06e");
    private static readonly ReglageTexte Titre = new("titre", "Titre", Groupes.Affichage, defaut: "Chambre", longueurMax: 10);

    [Fact]
    public void Un_nombre_est_ramene_entre_ses_bornes_et_arrondi_au_pas()
    {
        var g = Gestionnaire(Widget(Largeur));

        g.Changer("w", Largeur, 2000);
        Assert.Equal(960, g.Valeur("w", Largeur));
        g.Changer("w", Largeur, 529);
        Assert.Equal(520, g.Valeur("w", Largeur));
        g.Changer("w", Largeur, 10);
        Assert.Equal(480, g.Valeur("w", Largeur));
    }

    [Fact]
    public void Un_choix_inconnu_est_refuse_et_garde_la_valeur_precedente_ou_le_defaut()
    {
        var g = Gestionnaire(Widget(Style));

        g.Changer("w", Style, "plein");
        Assert.Equal("plein", g.Valeur("w", Style));
        g.Changer("w", Style, "néon");
        Assert.Equal("verre", g.Valeur("w", Style));
    }

    [Fact]
    public void Une_couleur_est_retenue_en_majuscules_et_une_couleur_invalide_vaut_le_defaut()
    {
        var g = Gestionnaire(Widget(Accent));
        Assert.Equal("#D6B06E", g.Valeur("w", Accent));

        g.Changer("w", Accent, " #7ce0b5 ");
        Assert.Equal("#7CE0B5", g.Valeur("w", Accent));
        g.Changer("w", Accent, "rouge");
        Assert.Equal("#D6B06E", g.Valeur("w", Accent));
    }

    [Fact]
    public void Le_nuancier_contient_toujours_le_defaut()
    {
        var r = new ReglageCouleur("c", "C", Groupes.Couleur, "#123456", ["#FFFFFF"]);
        Assert.Equal(["#123456", "#FFFFFF"], r.Nuancier);
    }

    [Fact]
    public void Un_texte_est_coupe_a_sa_longueur_et_sur_une_ligne()
    {
        var g = Gestionnaire(Widget(Titre));

        g.Changer("w", Titre, "  Salon\nde Léo, côté fenêtre ");
        Assert.Equal("Salon de L", g.Valeur("w", Titre));
    }

    [Fact]
    public void Une_valeur_retenue_d_un_autre_type_ou_hors_bornes_vaut_le_defaut()
    {
        File.WriteAllText(_dossier.Chemins.Reglages, """
            { "Widgets": { "w": { "Reglages": { "memoire": "oui", "largeur": 5000, "style": 3 } } } }
            """);
        var g = Gestionnaire(Widget(Memoire, Largeur, Style));

        Assert.True(g.Valeur("w", Memoire));
        Assert.Equal(960, g.Valeur("w", Largeur));
        Assert.Equal("verre", g.Valeur("w", Style));
    }

    [Fact]
    public void Les_reglages_sont_propres_a_chaque_widget()
    {
        var g = Gestionnaire(new WidgetFactice("a", "A") { ReglagesDeclares = [Memoire] },
            new WidgetFactice("b", "B") { ReglagesDeclares = [Memoire] });

        g.Changer("a", Memoire, false);

        Assert.False(g.Valeur("a", Memoire));
        Assert.True(g.Valeur("b", Memoire));
    }

    [Fact]
    public void Un_widget_allume_lit_ses_valeurs_et_est_prevenu_d_un_changement()
    {
        var w = Widget(Memoire, Largeur);
        var g = Gestionnaire(w);
        g.Allumer("w");
        var changes = new List<string>();
        w.Contexte!.ReglageChange += r => changes.Add(r.Cle);

        g.Changer("w", Largeur, 800);

        Assert.Equal(["largeur"], changes);
        Assert.Equal(800, w.Contexte.Valeur(Largeur));
    }

    [Fact]
    public void Une_valeur_inchangee_ne_previent_pas_le_widget()
    {
        var w = Widget(Largeur);
        var g = Gestionnaire(w);
        g.Allumer("w");
        var changes = 0;
        w.Contexte!.ReglageChange += _ => changes++;

        g.Changer("w", Largeur, 641);

        Assert.Equal(0, changes);
    }

    [Fact]
    public void Un_widget_eteint_n_est_plus_prevenu_mais_retrouve_la_valeur_au_rallumage()
    {
        var w = Widget(Largeur);
        var g = Gestionnaire(w);
        g.Allumer("w");
        var ancien = w.Contexte!;
        var changes = 0;
        ancien.ReglageChange += _ => changes++;
        g.Eteindre("w");

        g.Changer("w", Largeur, 900);
        g.Allumer("w");

        Assert.Equal(0, changes);
        Assert.Equal(900, w.Contexte!.Valeur(Largeur));
    }

    [Fact]
    public void Tout_par_defaut_efface_les_choix_et_previent_des_reglages_touches()
    {
        var w = Widget(Memoire, Largeur, Style);
        var g = Gestionnaire(w);
        g.Changer("w", Largeur, 900);
        g.Changer("w", Style, "plein");
        g.Allumer("w");
        var changes = new List<string>();
        w.Contexte!.ReglageChange += r => changes.Add(r.Cle);

        g.ToutParDefaut("w");

        Assert.Equal(["largeur", "style"], changes);
        Assert.Equal(640, Gestionnaire(Widget(Memoire, Largeur, Style)).Valeur("w", Largeur));
    }

    [Fact]
    public void Un_changement_non_enregistre_attend_l_enregistrement()
    {
        var g = Gestionnaire(Widget(Largeur));

        g.Changer("w", Largeur, 700, enregistrer: false);
        Assert.Equal(640, Gestionnaire(Widget(Largeur)).Valeur("w", Largeur));

        g.Enregistrer();
        Assert.Equal(700, Gestionnaire(Widget(Largeur)).Valeur("w", Largeur));
    }

    [Fact]
    public void Les_reglages_ne_touchent_pas_aux_options_du_widget()
    {
        var w = Widget(Memoire);
        var g = Gestionnaire(w);
        g.Allumer("w");
        w.Contexte!.Enregistrer(new OptionsEssai { Recents = 3 });

        g.Changer("w", Memoire, false);
        g.ToutParDefaut("w");

        Assert.Equal(3, w.Contexte.Lire<OptionsEssai>().Recents);
    }

    [Fact]
    public void Un_widget_qui_declare_deux_fois_la_meme_cle_est_refuse()
    {
        var autre = new ReglageInterrupteur("memoire", "Autre", Groupes.Design);
        Assert.Throws<ArgumentException>(() => Gestionnaire(Widget(Memoire, autre)));
    }

    [Fact]
    public void Un_reglage_non_declare_par_le_widget_est_refuse()
    {
        var g = Gestionnaire(Widget(Memoire));
        Assert.Throws<ArgumentException>(() => g.Changer("w", Largeur, 700));
    }

    [Fact]
    public void Une_declaration_incoherente_est_refusee_des_sa_creation()
    {
        Assert.Throws<ArgumentException>(() => new ReglageChoix("s", "S", Groupes.Design, [new Option("a", "A")], "b"));
        Assert.Throws<ArgumentException>(() => new ReglageNombre("n", "N", Groupes.Taille, 5, min: 10, max: 20));
        Assert.Throws<ArgumentException>(() => new ReglageCouleur("c", "C", Groupes.Couleur, "bleu"));
    }

    [Fact]
    public void Un_nombre_s_affiche_a_la_francaise_avec_son_unite()
    {
        var opacite = new ReglageNombre("o", "Opacité", Groupes.Design, 0.8, 0, 1, 0.05);
        Assert.Equal("0,85", opacite.Afficher(0.85));
        Assert.Equal("640\u202Fpx", Largeur.Afficher(640));
    }

    [Fact]
    public void Le_widget_peut_demander_l_ouverture_de_son_panneau()
    {
        var w = Widget(Memoire);
        Gestionnaire(w).Allumer("w");

        w.Contexte!.OuvrirReglages();

        Assert.Equal(["w"], _services.PanneauxOuverts);
    }

    public sealed class OptionsEssai
    {
        public int Recents { get; set; }
    }
}
