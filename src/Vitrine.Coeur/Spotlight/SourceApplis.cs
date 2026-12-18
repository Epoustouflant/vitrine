using System.Text.RegularExpressions;

namespace Vitrine.Coeur.Spotlight;

/// <summary>
/// Une appli du dossier des applis de Windows (<c>shell:AppsFolder</c>), celui du menu Démarrer :
/// applis de bureau et du Store, qu'Everything ne voit pas.
/// </summary>
/// <param name="Id">Nom d'analyse dans le dossier des applis (AppUserModelID ou chemin).</param>
/// <param name="Chemin">L'exe sur le disque, s'il est connu.</param>
/// <param name="Alias">Autres noms sous lesquels on la cherche (« Recycle Bin » pour la Corbeille).</param>
public sealed partial record Appli(string Nom, string Id, string? Chemin, IReadOnlyList<string>? Alias = null)
{
    /// <summary>Un emplacement de Windows (« shell:RecycleBinFolder ») : il s'ouvre tel quel.</summary>
    public bool EstEmplacement => EstShell(Id);

    internal static bool EstShell(string id) => id.StartsWith("shell:", StringComparison.OrdinalIgnoreCase);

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

/// <summary>
/// Les emplacements de Windows qui ne sont ni des applis ni des dossiers du disque : absents du menu
/// Démarrer comme d'Everything, on les ouvre d'habitude par Win+R et « shell:… ».
/// </summary>
public static class EmplacementsWindows
{
    public static IReadOnlyList<Appli> Tous { get; } =
    [
        new("Corbeille", "shell:RecycleBinFolder", null, ["Recycle Bin", "Poubelle"]),
        new("Ce PC", "shell:MyComputerFolder", null, ["This PC", "Poste de travail", "Ordinateur"]),
        new("Panneau de configuration", "shell:ControlPanelFolder", null, ["Control Panel"]),
        new("Réseau", "shell:NetworkPlacesFolder", null, ["Network"]),
        new("Connexions réseau", "shell:ConnectionsFolder", null, ["Network Connections", "Cartes réseau"]),
        new("Programmes et fonctionnalités", "shell:ChangeRemoveProgramsFolder", null, ["Programs and Features", "Désinstaller un programme"]),
        new("Imprimantes", "shell:PrintersFolder", null, ["Printers"]),
        new("Polices", "shell:Fonts", null, ["Fonts"]),
        new("Dossier Démarrage", "shell:Startup", null, ["Startup", "Démarrage"]),
    ];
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
            .Select(a => (Appli: a, Score: Score(a, requete.Texte)))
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
        if (Appli.EstShell(resultat.Cle))
            return [new ActionResultat("Ouvrir", Geste.Entree, () => lanceur.Ouvrir(resultat.Cle))];
        var ouvrir = new ActionResultat("Ouvrir", Geste.Entree, () => lanceur.Ouvrir($@"shell:AppsFolder\{resultat.Cle}"));
        if (resultat.Detail == "Appli") return [ouvrir];
        return [ouvrir, new ActionResultat("Ouvrir son dossier", Geste.CtrlEntree, () => lanceur.Ouvrir(resultat.Detail))];
    }

    /// <summary>Le meilleur score du nom et des autres noms.</summary>
    private static int? Score(Appli a, string texte) =>
        (a.Alias ?? []).Prepend(a.Nom).Select(n => Correspondance.Score(n, texte)).Where(s => s is not null).Min();

    private Resultat Traduire(Appli a)
    {
        if (a.EstEmplacement) return new Resultat(Id, Applis, Genre.Appli, a.Nom, "Windows", a.Id, "Appli");
        var dossier = a.Chemin is { } c && c.LastIndexOf('\\') is > 0 and var i ? c[..i] : null;
        return new Resultat(Id, Applis, Genre.Appli, a.Nom, dossier ?? "Appli", a.Id, "Appli");
    }
}
