namespace Vitrine.Coeur.Spotlight;

/// <summary>Un groupe affiché (« Dossiers ») et ses résultats.</summary>
public sealed record GroupeResultats(string Nom, IReadOnlyList<Resultat> Resultats);

/// <summary>Une source qui n'a pas pu répondre : message à afficher, bouton éventuel.</summary>
public sealed record Panne(string Source, string Message, ActionResultat? Remede);

/// <summary>Ce que la barre affiche pour un texte et un filtre.</summary>
public sealed record Reponse(string Texte, string Filtre, IReadOnlyList<GroupeResultats> Groupes, IReadOnlyList<Panne> Pannes);

/// <summary>
/// Interroge les sources à chaque frappe, sur des fils de fond, et rassemble leurs réponses par
/// groupe. Une nouvelle recherche annule la précédente, dont la réponse est jetée (null).
/// </summary>
/// <param name="journaliser">Note une erreur imprévue d'une source (le journal du widget).</param>
public sealed class MoteurRecherche(IReadOnlyList<ISource> sources, Action<string> journaliser)
{
    public const string Tout = "Tout";

    /// <summary>Résultats demandés par groupe quand tous les groupes sont affichés.</summary>
    public const int MaxSurTout = 5;

    /// <summary>Résultats demandés quand un seul groupe est affiché (filtre de Tab).</summary>
    public const int MaxSurFiltre = 40;

    private readonly Lock _verrou = new();
    private CancellationTokenSource? _enCours;
    private long _numero;

    /// <summary>« Tout », puis les groupes de chaque source : ce que Tab parcourt.</summary>
    public IReadOnlyList<string> Filtres { get; } = [Tout, .. sources.SelectMany(s => s.Groupes).Distinct()];

    /// <summary>
    /// La réponse pour ce texte et ce filtre, ou null si une recherche plus récente l'a dépassée.
    /// Rien de tapé : réponse vide, aucune source interrogée.
    /// </summary>
    public async Task<Reponse?> Chercher(string texte, string filtre)
    {
        // L'ancien jeton n'est pas libéré : la recherche abandonnée s'en sert encore (sans minuterie, rien ne fuit).
        CancellationToken annulation;
        long numero;
        lock (_verrou)
        {
            _enCours?.Cancel();
            _enCours = new CancellationTokenSource();
            annulation = _enCours.Token;
            numero = ++_numero;
        }

        texte = texte.Trim();
        if (texte.Length == 0) return new Reponse(texte, filtre, [], []);

        var groupe = filtre == Tout ? null : filtre;
        var requete = new Requete(texte, groupe, groupe is null ? MaxSurTout : MaxSurFiltre);
        var interrogees = sources.Where(s => groupe is null || s.Groupes.Contains(groupe)).ToList();
        var reponses = await Task.WhenAll(interrogees.Select(s => Task.Run(() => Interroger(s, requete, annulation))));

        lock (_verrou)
        {
            if (numero != _numero) return null;
        }

        var resultats = reponses.SelectMany(r => r.Resultats).ToList();
        var groupes = Filtres
            .Select(nom => new GroupeResultats(nom, resultats.Where(r => r.Groupe == nom).ToList()))
            .Where(g => g.Resultats.Count > 0)
            .ToList();
        var pannes = reponses.Where(r => r.Panne is not null).Select(r => r.Panne!).ToList();
        return new Reponse(texte, filtre, groupes, pannes);
    }

    /// <summary>Les actions d'un résultat, d'après sa source ; aucune si elle n'existe plus.</summary>
    public IReadOnlyList<ActionResultat> Actions(Resultat resultat) =>
        sources.FirstOrDefault(s => s.Id == resultat.Source)?.Actions(resultat) ?? [];

    private async Task<(IReadOnlyList<Resultat> Resultats, Panne? Panne)> Interroger(ISource source, Requete requete, CancellationToken jeton)
    {
        try
        {
            jeton.ThrowIfCancellationRequested();
            return (await source.Chercher(requete, jeton), null);
        }
        catch (OperationCanceledException)
        {
            return ([], null);
        }
        catch (SourceIndisponibleException e)
        {
            return ([], new Panne(source.Id, e.Message, e.Remede));
        }
        catch (Exception e)
        {
            journaliser($"recherche dans {source.Id} : {e.GetType().Name} : {e.Message}");
            return ([], new Panne(source.Id, $"Recherche impossible dans {source.Id} : voir le journal", null));
        }
    }
}
