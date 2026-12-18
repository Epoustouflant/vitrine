using Vitrine.Coeur.Spotlight;

namespace Vitrine.Tests.Spotlight;

public sealed class CatalogueFactice : ICatalogueApplis
{
    public List<Appli> Applis { get; set; } = [];
    public int Lectures { get; private set; }

    public IReadOnlyList<Appli> Lire()
    {
        Lectures++;
        return Applis.ToList();
    }
}

public sealed class SourceApplisTests
{
    private readonly CatalogueFactice _catalogue = new()
    {
        Applis =
        [
            new("Discord", "com.squirrel.Discord.Discord", null),
            new("OBS Studio", @"{6D809377-6AF0-444B-8957-A3773F02200E}\obs-studio\bin\64bit\obs64.exe",
                @"C:\Program Files\obs-studio\bin\64bit\obs64.exe"),
            new("Uninstall OBS Studio", "obs-uninstall", @"C:\Program Files\obs-studio\uninstall.exe"),
            new("Visual Studio Code", "Microsoft.VisualStudioCode", @"C:\Users\leoml\AppData\Local\Programs\Microsoft VS Code\Code.exe"),
            new("Calculatrice", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", null),
        ],
    };

    private readonly LanceurFactice _lanceur = new();
    private readonly SourceApplis _source;

    public SourceApplisTests() => _source = new SourceApplis(_catalogue, _lanceur);

    private Task<IReadOnlyList<Resultat>> Chercher(string texte, int max = 5) =>
        _source.Chercher(new Requete(texte, null, max), CancellationToken.None);

    [Fact]
    public async Task Une_appli_trouvee_montre_son_dossier()
    {
        var obs = Assert.Single(await Chercher("obs"));

        Assert.Equal(
            new Resultat("applis", "Applis", Genre.Appli, "OBS Studio", @"C:\Program Files\obs-studio\bin\64bit",
                @"{6D809377-6AF0-444B-8957-A3773F02200E}\obs-studio\bin\64bit\obs64.exe", "Appli"),
            obs);
    }

    [Fact]
    public async Task Une_appli_du_store_dit_simplement_appli()
    {
        var calculatrice = Assert.Single(await Chercher("calc"));

        Assert.Equal("Appli", calculatrice.Detail);
    }

    [Fact]
    public async Task Les_desinstalleurs_ne_sont_pas_proposes() =>
        Assert.DoesNotContain(await Chercher("obs"), r => r.Titre.StartsWith("Uninstall"));

    [Fact]
    public async Task Le_debut_du_nom_passe_devant_et_le_nombre_est_borne()
    {
        _catalogue.Applis.Add(new("Code Blocks", "codeblocks", null));

        var resultats = await Chercher("co", max: 2);

        Assert.Equal(["Code Blocks", "Visual Studio Code"], resultats.Select(r => r.Titre));
    }

    [Fact]
    public async Task Le_catalogue_n_est_lu_qu_une_fois_puis_a_chaque_rafraichissement()
    {
        await Chercher("obs");
        await Chercher("code");
        Assert.Equal(1, _catalogue.Lectures);

        _catalogue.Applis.Add(new("Obsidian", "md.obsidian", null));
        _source.Rafraichir();

        Assert.Equal(2, _catalogue.Lectures);
        Assert.Contains(await Chercher("obs"), r => r.Titre == "Obsidian");
    }

    [Fact]
    public void Une_appli_s_ouvre_par_le_dossier_des_applis_et_montre_son_dossier()
    {
        var obs = new Resultat("applis", "Applis", Genre.Appli, "OBS Studio", @"C:\Program Files\obs-studio\bin\64bit", "obs-id");

        var actions = _source.Actions(obs);
        foreach (var a in actions) a.Executer();

        Assert.Equal([Geste.Entree, Geste.CtrlEntree], actions.Select(a => a.Geste));
        Assert.Equal([@"ouvrir shell:AppsFolder\obs-id", @"ouvrir C:\Program Files\obs-studio\bin\64bit"], _lanceur.Journal);
    }

    [Fact]
    public void Une_appli_sans_dossier_connu_ne_fait_que_s_ouvrir()
    {
        var calc = new Resultat("applis", "Applis", Genre.Appli, "Calculatrice", "Appli", "calc-id");

        Assert.Equal([Geste.Entree], _source.Actions(calc).Select(a => a.Geste));
    }

    [Fact]
    public async Task Un_emplacement_de_windows_se_trouve_par_son_nom_ou_un_autre_nom()
    {
        _catalogue.Applis.Add(new("Corbeille", "shell:RecycleBinFolder", null, ["Recycle Bin", "Poubelle"]));

        foreach (var frappe in new[] { "corb", "recycle", "poubelle" })
        {
            var corbeille = Assert.Single(await Chercher(frappe));
            Assert.Equal(new Resultat("applis", "Applis", Genre.Appli, "Corbeille", "Windows", "shell:RecycleBinFolder", "Appli"), corbeille);
        }
    }

    [Fact]
    public void Un_emplacement_de_windows_s_ouvre_tel_quel()
    {
        var corbeille = new Resultat("applis", "Applis", Genre.Appli, "Corbeille", "Windows", "shell:RecycleBinFolder", "Appli");

        var actions = _source.Actions(corbeille);
        foreach (var a in actions) a.Executer();

        Assert.Equal([Geste.Entree], actions.Select(a => a.Geste));
        Assert.Equal(["ouvrir shell:RecycleBinFolder"], _lanceur.Journal);
    }

    [Fact]
    public void Les_emplacements_de_windows_comprennent_la_corbeille()
    {
        var corbeille = Assert.Single(EmplacementsWindows.Tous, e => e.Id == "shell:RecycleBinFolder");

        Assert.Equal("Corbeille", corbeille.Nom);
        Assert.All(EmplacementsWindows.Tous, e => Assert.StartsWith("shell:", e.Id));
    }

    [Theory]
    [InlineData(@"{6D809377-6AF0-444B-8957-A3773F02200E}\obs-studio\bin\64bit\obs64.exe", @"C:\Program Files\obs-studio\bin\64bit\obs64.exe")]
    [InlineData(@"C:\Outils\truc.exe", @"C:\Outils\truc.exe")]
    [InlineData("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", null)]
    [InlineData(@"{00000000-0000-0000-0000-000000000000}\x.exe", null)]
    public void Le_chemin_d_une_appli_se_deduit_de_son_identifiant(string id, string? attendu)
    {
        string? DossierConnu(Guid g) =>
            g == new Guid("6D809377-6AF0-444B-8957-A3773F02200E") ? @"C:\Program Files" : null;

        Assert.Equal(attendu, Appli.CheminDepuisId(id, DossierConnu));
    }
}
