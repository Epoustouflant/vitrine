using System.Text.RegularExpressions;

namespace Vitrine.Coeur.Spotlight;

/// <summary>
/// Une appli du dossier des applis de Windows (<c>shell:AppsFolder</c>), celui du menu Démarrer :
/// applis de bureau et du Store, qu'Everything ne voit pas.
/// </summary>
/// <param name="Id">Nom d'analyse dans le dossier des applis (AppUserModelID ou chemin).</param>
/// <param name="Chemin">L'exe sur le disque, s'il est connu.</param>
public sealed partial record Appli(string Nom, string Id, string? Chemin)
{
    /// <summary>
    /// Le chemin de l'exe tiré de l'identifiant : un chemin complet, ou un dossier connu de Windows
    /// suivi d'un chemin (« {6D80…}\obs-studio\…\obs64.exe »). Null pour une appli du Store.
    /// </summary>
    public static string? CheminDepuisId(string id, Func<Guid, string?> dossierConnu)
    {
        if (CheminWindows().IsMatch(id)) return id;
        var m = DossierConnu().Match(id);
        if (!m.Success || dossierConnu(Guid.Parse(m.Groups[1].Value)) is not { } dossier) return null;
        return $"{dossier.TrimEnd('\\')}\\{m.Groups[2].Value}";
    }

    [GeneratedRegex(@"^([A-Za-z]:\\|\\\\)")]
    private static partial Regex CheminWindows();

    [GeneratedRegex(@"^\{([0-9A-Fa-f-]{36})\}\\(.+)$")]
    private static partial Regex DossierConnu();
}

/// <summary>Lit les applis installées. Sur le PC : le dossier des applis ; en test, simulé.</summary>
public interface ICatalogueApplis
{
    /// <summary>Bloquant (quelques dizaines de ms) : appelé sur un fil de fond.</summary>
    IReadOnlyList<Appli> Lire();
}

/// <summary>
/// Les applis, cherchées par leur nom. Le catalogue est lu une fois, puis relu à la demande
/// (<see cref="Rafraichir"/>, à l'ouverture de la barre), jamais en boucle.
/// </summary>
public sealed class SourceApplis(ICatalogueApplis catalogue, ILanceur lanceur) : ISource
{
    public const string Applis = "Applis";
    private static readonly string[] Desinstalleurs = ["Uninstall", "Désinstaller", "Desinstaller"];

    private readonly Lock _verrou = new();
    private IReadOnlyList<Appli>? _applis;

    public string Id => "applis";
    public IReadOnlyList<string> Groupes { get; } = [Applis];

    /// <summary>Relit le catalogue (bloquant : sur un fil de fond).</summary>
    public void Rafraichir()
    {
        var applis = catalogue.Lire()
            .Where(a => !Desinstalleurs.Any(d => a.Nom.StartsWith(d, StringComparison.OrdinalIgnoreCase)))
            .DistinctBy(a => a.Nom, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        lock (_verrou) _applis = applis;
    }

    public Task<IReadOnlyList<Resultat>> Chercher(Requete requete, CancellationToken jeton)
    {
        IReadOnlyList<Appli>? applis;
        lock (_verrou) applis = _applis;
        if (applis is null)
        {
            Rafraichir();
            lock (_verrou) applis = _applis!;
        }
        jeton.ThrowIfCancellationRequested();

        IReadOnlyList<Resultat> resultats = applis
            .Select(a => (Appli: a, Score: Correspondance.Score(a.Nom, requete.Texte)))
            .Where(x => x.Score is not null)
            .OrderBy(x => x.Score)
            .ThenBy(x => x.Appli.Nom.Length)
            .ThenBy(x => x.Appli.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Take(requete.Max)
            .Select(x => Traduire(x.Appli))
            .ToList();
        return Task.FromResult(resultats);
    }

    public IReadOnlyList<ActionResultat> Actions(Resultat resultat)
    {
        var ouvrir = new ActionResultat("Ouvrir", Geste.Entree, () => lanceur.Ouvrir($@"shell:AppsFolder\{resultat.Cle}"));
        if (resultat.Detail == "Appli") return [ouvrir];
        return [ouvrir, new ActionResultat("Ouvrir son dossier", Geste.CtrlEntree, () => lanceur.Ouvrir(resultat.Detail))];
    }

    private Resultat Traduire(Appli a)
    {
        var dossier = a.Chemin is { } c && c.LastIndexOf('\\') is > 0 and var i ? c[..i] : null;
        return new Resultat(Id, Applis, Genre.Appli, a.Nom, dossier ?? "Appli", a.Id, "Appli");
    }
}
