namespace Vitrine.Coeur.Spotlight;

/// <summary>
/// Dossiers et fichiers trouvés par Everything. Les deux genres sont cherchés à part, pour que
/// les dossiers ne soient pas noyés sous les fichiers.
/// </summary>
public sealed class SourceEverything(IEverything everything, ILanceur lanceur, Func<DateTime> maintenant) : ISource
{
    public const string Dossiers = "Dossiers";
    public const string Fichiers = "Fichiers";

    /// <summary>Dossiers de Windows sans intérêt pour une recherche (traces, cache, corbeille), écartés.</summary>
    private const string Ecartes = @" !C:\Windows\Prefetch\ !C:\Windows\WinSxS\ !C:\Windows\ServiceProfiles\ !\$Recycle.Bin\";

    public string Id => "everything";
    public IReadOnlyList<string> Groupes { get; } = [Dossiers, Fichiers];

    public Task<IReadOnlyList<Resultat>> Chercher(Requete requete, CancellationToken jeton)
    {
        var resultats = new List<Resultat>();
        try
        {
            if (requete.Groupe is null or Dossiers)
            {
                jeton.ThrowIfCancellationRequested();
                resultats.AddRange(everything.Chercher($"folder: {requete.Texte}{Ecartes}", requete.Max).Select(Traduire));
            }
            if (requete.Groupe is null or Fichiers)
            {
                jeton.ThrowIfCancellationRequested();
                resultats.AddRange(everything.Chercher($"file: {requete.Texte}{Ecartes}", requete.Max).Select(Traduire));
            }
        }
        catch (EverythingIndisponibleException e)
        {
            throw e.Raison switch
            {
                RaisonIndisponible.Ferme => new SourceIndisponibleException("Everything est fermé",
                    new ActionResultat("Lancer Everything", Geste.Entree, everything.Lancer)),
                RaisonIndisponible.BibliothequeAbsente => new SourceIndisponibleException(
                    "Everything64.dll manque : réinstalle Vitrine"),
                _ => new SourceIndisponibleException($"Everything ne répond pas ({e.Message})"),
            };
        }
        return Task.FromResult<IReadOnlyList<Resultat>>(resultats);
    }

    public IReadOnlyList<ActionResultat> Actions(Resultat resultat) =>
    [
        new("Ouvrir", Geste.Entree, () => lanceur.Ouvrir(resultat.Cle)),
        new("Afficher dans le dossier", Geste.CtrlEntree, () => lanceur.Montrer(resultat.Cle)),
        new("Copier le chemin", Geste.CtrlC, () => lanceur.Copier(resultat.Cle)),
    ];

    private Resultat Traduire(EntreeEverything e)
    {
        var info = e.EstDossier
            ? e.Modifie is { } quand ? Formats.Jour(quand, maintenant()) : null
            : e.Taille is { } taille ? Formats.Taille(taille) : null;
        return new Resultat(Id, e.EstDossier ? Dossiers : Fichiers, e.EstDossier ? Genre.Dossier : Genre.Fichier,
            e.Nom, e.Dossier, e.CheminComplet, info);
    }
}
