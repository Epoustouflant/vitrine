using Vitrine.Coeur.Spotlight;

namespace Vitrine.Tests.Spotlight;

/// <summary>Everything simulé : rend les entrées voulues par recherche, ou une panne.</summary>
public sealed class EverythingFactice : IEverything
{
    public Dictionary<string, List<EntreeEverything>> Index { get; } = [];
    public List<(string Recherche, int Max)> Recherches { get; } = [];
    public RaisonIndisponible? Panne { get; set; }
    public int Lancements { get; private set; }

    public IReadOnlyList<EntreeEverything> Chercher(string recherche, int max)
    {
        Recherches.Add((recherche, max));
        if (Panne is { } p) throw new EverythingIndisponibleException(p);
        return Index.TryGetValue(recherche, out var e) ? e.Take(max).ToList() : [];
    }

    public void Lancer() => Lancements++;
}

/// <summary>Lanceur simulé : retient ce qu'on lui a demandé d'ouvrir.</summary>
public sealed class LanceurFactice : ILanceur
{
    public List<string> Journal { get; } = [];
    public void Ouvrir(string cible) => Journal.Add($"ouvrir {cible}");
    public void Montrer(string chemin) => Journal.Add($"montrer {chemin}");
    public void Copier(string texte) => Journal.Add($"copier {texte}");
}

public sealed class SourceEverythingTests
{
    // Ce qu'Everything reçoit : la frappe, puis les dossiers de Windows sans intérêt écartés.
    private const string Ecartes = @" !C:\Windows\Prefetch\ !C:\Windows\WinSxS\ !C:\Windows\ServiceProfiles\ !\$Recycle.Bin\";

    private static readonly DateTime Maintenant = new(2026, 12, 13, 16, 42, 0);
    private readonly EverythingFactice _everything = new();
    private readonly LanceurFactice _lanceur = new();
    private readonly SourceEverything _source;

    public SourceEverythingTests()
    {
        _source = new SourceEverything(_everything, _lanceur, () => Maintenant);
        _everything.Index["folder: obs" + Ecartes] =
        [
            new("obs-studio", @"C:\Users\leoml\AppData\Roaming", true, null, new DateTime(2026, 12, 13, 9, 0, 0)),
            new("obs", @"C:\Users\leoml\dev\temoin", true, null, new DateTime(2026, 12, 10, 9, 0, 0)),
        ];
        _everything.Index["file: obs" + Ecartes] =
        [
            new("Sans_nom.json", @"C:\Users\leoml\AppData\Roaming\obs-studio\basic\scenes", false, 49_152, null),
        ];
    }

    [Fact]
    public async Task Sur_tout_les_dossiers_et_les_fichiers_sont_cherches_a_part()
    {
        var resultats = await _source.Chercher(new Requete("obs", null, 5), CancellationToken.None);

        Assert.Equal([("folder: obs" + Ecartes, 5), ("file: obs" + Ecartes, 5)], _everything.Recherches);
        Assert.Equal(
            [
                new Resultat("everything", "Dossiers", Genre.Dossier, "obs-studio", @"C:\Users\leoml\AppData\Roaming",
                    @"C:\Users\leoml\AppData\Roaming\obs-studio", "aujourd'hui"),
                new Resultat("everything", "Dossiers", Genre.Dossier, "obs", @"C:\Users\leoml\dev\temoin",
                    @"C:\Users\leoml\dev\temoin\obs", "10 déc."),
                new Resultat("everything", "Fichiers", Genre.Fichier, "Sans_nom.json",
                    @"C:\Users\leoml\AppData\Roaming\obs-studio\basic\scenes",
                    @"C:\Users\leoml\AppData\Roaming\obs-studio\basic\scenes\Sans_nom.json", "48 Ko"),
            ],
            resultats);
        Assert.Equal("JSON", resultats[2].Extension);
    }

    [Fact]
    public async Task Un_filtre_ne_cherche_que_son_genre()
    {
        var resultats = await _source.Chercher(new Requete("obs", "Fichiers", 40), CancellationToken.None);

        Assert.Equal([("file: obs" + Ecartes, 40)], _everything.Recherches);
        Assert.All(resultats, r => Assert.Equal(Genre.Fichier, r.Genre));
    }

    [Fact]
    public async Task Everything_ferme_donne_une_panne_qui_propose_de_le_lancer()
    {
        _everything.Panne = RaisonIndisponible.Ferme;

        var e = await Assert.ThrowsAsync<SourceIndisponibleException>(
            () => _source.Chercher(new Requete("edf", null, 5), CancellationToken.None));

        Assert.Equal("Everything est fermé", e.Message);
        Assert.Equal("Lancer Everything", e.Remede!.Libelle);
        e.Remede.Executer();
        Assert.Equal(1, _everything.Lancements);
    }

    [Fact]
    public async Task Sans_la_bibliotheque_du_sdk_la_panne_dit_de_reinstaller()
    {
        _everything.Panne = RaisonIndisponible.BibliothequeAbsente;

        var e = await Assert.ThrowsAsync<SourceIndisponibleException>(
            () => _source.Chercher(new Requete("edf", null, 5), CancellationToken.None));

        Assert.Contains("réinstalle Vitrine", e.Message);
        Assert.Null(e.Remede);
    }

    [Fact]
    public async Task Une_recherche_deja_abandonnee_n_interroge_pas_everything()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _source.Chercher(new Requete("obs", null, 5), new CancellationToken(canceled: true)));

        Assert.Empty(_everything.Recherches);
    }

    [Fact]
    public void Un_fichier_s_ouvre_se_montre_dans_son_dossier_ou_donne_son_chemin()
    {
        var fichier = new Resultat("everything", "Fichiers", Genre.Fichier, "a.pdf", @"D:\Docs", @"D:\Docs\a.pdf");

        var actions = _source.Actions(fichier);
        foreach (var a in actions) a.Executer();

        Assert.Equal([Geste.Entree, Geste.CtrlEntree, Geste.CtrlC], actions.Select(a => a.Geste));
        Assert.Equal([@"ouvrir D:\Docs\a.pdf", @"montrer D:\Docs\a.pdf", @"copier D:\Docs\a.pdf"], _lanceur.Journal);
    }
}
