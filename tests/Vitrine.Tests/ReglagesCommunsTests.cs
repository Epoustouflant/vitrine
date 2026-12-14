using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

public sealed class ReglagesCommunsTests : IDisposable
{
    private static readonly ReglageInterrupteur Memoire = new("memoire", "Mémoire", Groupes.Affichage, defaut: true);

    private readonly DossierTemporaire _dossier = new();
    private readonly ServicesFactices _services;
    private readonly MagasinReglages _magasin;

    public ReglagesCommunsTests()
    {
        _services = new ServicesFactices(new Journal(_dossier.Chemins.Journal));
        _magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        _magasin.Charger();
    }

    public void Dispose() => _dossier.Dispose();

    /// <summary>Comme l'app : la plaque pour les widgets « posés » (ici, ceux dont l'id commence par p).</summary>
    private GestionnaireWidgets Gestionnaire(params IWidget[] widgets) =>
        new(widgets, _magasin, _services, w => w.Id.StartsWith('p') ? Plaque.Reglages : []);

    [Fact]
    public void Un_widget_pose_a_ses_reglages_puis_ceux_de_la_plaque()
    {
        var g = Gestionnaire(new WidgetFactice("pose", "Posé") { ReglagesDeclares = [Memoire] },
            new WidgetFactice("barre", "Barre") { ReglagesDeclares = [Memoire] });

        Assert.Equal(["memoire", .. Plaque.Reglages.Select(r => r.Cle)], g.ReglagesDe("pose").Select(r => r.Cle));
        Assert.Equal(["memoire"], g.ReglagesDe("barre").Select(r => r.Cle));
    }

    [Fact]
    public void La_plaque_par_defaut_garde_le_verre_des_maquettes()
    {
        var g = Gestionnaire(new WidgetFactice("pose", "Posé"));

        Assert.Equal(20, g.Valeur("pose", Plaque.Flou));
        Assert.Equal(45, g.Valeur("pose", Plaque.Opacite));
        Assert.Equal("#16181E", g.Valeur("pose", Plaque.Teinte));
        Assert.True(g.Valeur("pose", Plaque.Bordure));
        Assert.Equal("arrondis", g.Valeur("pose", Plaque.Coins));
        Assert.Equal(8, Plaque.Rayon(g.Valeur("pose", Plaque.Coins)));
    }

    [Fact]
    public void Chaque_widget_pose_a_sa_propre_plaque()
    {
        var g = Gestionnaire(new WidgetFactice("p1", "Un"), new WidgetFactice("p2", "Deux"));

        g.Changer("p1", Plaque.Opacite, 40);

        Assert.Equal(40, g.Valeur("p1", Plaque.Opacite));
        Assert.Equal(45, g.Valeur("p2", Plaque.Opacite));
    }

    [Fact]
    public void Un_reglage_de_plaque_change_previent_le_socle_meme_widget_eteint_mais_pas_le_widget()
    {
        var w = new WidgetFactice("pose", "Posé") { ReglagesDeclares = [Memoire] };
        var g = Gestionnaire(w);
        var socle = new List<string>();
        g.ReglageChange += (id, r) => socle.Add($"{id}/{r.Cle}");

        g.Changer("pose", Plaque.Bordure, false);
        g.Allumer("pose");
        var widget = new List<string>();
        w.Contexte!.ReglageChange += r => widget.Add(r.Cle);
        g.Changer("pose", Plaque.Coins, "carres");
        g.Changer("pose", Memoire, false);

        Assert.Equal(["pose/verre.bordure", "pose/verre.coins", "pose/memoire"], socle);
        Assert.Equal(["memoire"], widget);
    }

    [Fact]
    public void Tout_par_defaut_remet_aussi_la_plaque()
    {
        var g = Gestionnaire(new WidgetFactice("pose", "Posé"));
        g.Changer("pose", Plaque.Teinte, "#0E1A2B");
        var socle = new List<string>();
        g.ReglageChange += (_, r) => socle.Add(r.Cle);

        g.ToutParDefaut("pose");

        Assert.Equal("#16181E", g.Valeur("pose", Plaque.Teinte));
        Assert.Equal(["verre.teinte"], socle);
    }

    [Fact]
    public void Un_widget_qui_reprend_une_cle_de_la_plaque_est_refuse()
    {
        var copie = new ReglageInterrupteur("verre.bordure", "Bordure", Groupes.Design);
        Assert.Throws<ArgumentException>(() => Gestionnaire(new WidgetFactice("pose", "Posé") { ReglagesDeclares = [copie] }));
    }

    [Theory]
    [InlineData("carres", CoinsWindows.Petits, 4)]
    [InlineData("arrondis", CoinsWindows.Arrondis, 8)]
    public void Les_coins_sont_ceux_que_Windows_sait_arrondir_avec_ou_sans_flou(string coins, CoinsWindows attendu, double rayon)
    {
        Assert.Equal(attendu, Plaque.CoinsDeWindows(coins));
        Assert.Equal(rayon, Plaque.Rayon(coins));
    }

    [Fact]
    public void Des_coins_ronds_retenus_avant_valent_arrondis()
    {
        File.WriteAllText(_dossier.Chemins.Reglages, """{ "Widgets": { "pose": { "Reglages": { "verre.coins": "ronds" } } } }""");
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        var g = new GestionnaireWidgets([new WidgetFactice("pose", "Posé")], magasin, _services, _ => Plaque.Reglages);

        Assert.Equal("arrondis", g.Valeur("pose", Plaque.Coins));
    }

    [Fact]
    public void Ramener_le_flou_a_zero_remet_l_opacite_d_avant_et_le_remettre_celle_de_la_maquette()
    {
        var g = Gestionnaire(new WidgetFactice("pose", "Posé"));
        var socle = new List<string>();
        g.ReglageChange += (_, r) => socle.Add(r.Cle);

        g.Changer("pose", Plaque.Flou, 0);
        Assert.Equal(80, g.Valeur("pose", Plaque.Opacite));
        g.Changer("pose", Plaque.Opacite, 90);
        g.Changer("pose", Plaque.Flou, 12);
        Assert.Equal(45, g.Valeur("pose", Plaque.Opacite));

        Assert.Equal(["verre.flou", "verre.opacite", "verre.opacite", "verre.flou", "verre.opacite"], socle);
    }

    [Fact]
    public void Doser_le_flou_sans_passer_par_zero_garde_l_opacite_choisie()
    {
        var g = Gestionnaire(new WidgetFactice("pose", "Posé"));
        g.Changer("pose", Plaque.Opacite, 0);

        g.Changer("pose", Plaque.Flou, 36);

        Assert.Equal(36, g.Valeur("pose", Plaque.Flou));
        Assert.Equal(0, g.Valeur("pose", Plaque.Opacite));
    }

    [Fact]
    public void L_ancien_flou_oui_ou_non_retenu_vaut_le_flou_par_defaut()
    {
        File.WriteAllText(_dossier.Chemins.Reglages, """
            { "Widgets": { "pose": { "Reglages": { "verre.flou": true } } } }
            """);
        var magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        magasin.Charger();
        var g = new GestionnaireWidgets([new WidgetFactice("pose", "Posé")], magasin, _services, _ => Plaque.Reglages);

        Assert.Equal(20, g.Valeur("pose", Plaque.Flou));
    }

    /// <summary>
    /// Posées à 45 % sur le flou de Windows, déjà sombre, des teintes trop voisines ne se voient
    /// pas (retour de Léo : « la teinte ne change rien ») : chaque paire doit s'écarter nettement.
    /// </summary>
    [Fact]
    public void Les_teintes_du_nuancier_se_distinguent_nettement()
    {
        static (int R, int G, int B) Rvb(string c) =>
            (Convert.ToInt32(c[1..3], 16), Convert.ToInt32(c[3..5], 16), Convert.ToInt32(c[5..7], 16));
        var teintes = Plaque.Teinte.Nuancier;
        foreach (var a in teintes)
        foreach (var b in teintes.Where(b => b != a))
        {
            var (x, y) = (Rvb(a), Rvb(b));
            var ecart = Math.Abs(x.R - y.R) + Math.Abs(x.G - y.G) + Math.Abs(x.B - y.B);
            Assert.True(ecart >= 60, $"{a} et {b} trop proches ({ecart})");
        }
    }
}
