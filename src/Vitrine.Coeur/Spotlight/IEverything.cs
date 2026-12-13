namespace Vitrine.Coeur.Spotlight;

/// <summary>
/// Le client Everything 1.4, joint par son SDK (IPC). Sur le PC : <c>EverythingSdk</c> de l'app,
/// qui appelle <c>Everything64.dll</c> ; en test : une version simulée.
/// </summary>
public interface IEverything
{
    /// <summary>
    /// Cherche avec la syntaxe d'Everything (« folder: obs »), au plus <paramref name="max"/>
    /// entrées, les plus récemment modifiées d'abord. Bloquant, appelé sur un fil de fond.
    /// </summary>
    /// <exception cref="EverythingIndisponibleException">Client fermé ou SDK absent.</exception>
    IReadOnlyList<EntreeEverything> Chercher(string recherche, int max);

    /// <summary>Lance le client Everything (en arrière-plan).</summary>
    void Lancer();
}

/// <param name="Dossier">Dossier qui contient l'entrée.</param>
/// <param name="Taille">En octets, pour un fichier.</param>
public sealed record EntreeEverything(string Nom, string Dossier, bool EstDossier, long? Taille, DateTime? Modifie)
{
    public string CheminComplet => $"{Dossier.TrimEnd('\\')}\\{Nom}";
}

public enum RaisonIndisponible
{
    /// <summary>Le client Everything ne tourne pas (pas de réponse à l'IPC).</summary>
    Ferme,

    /// <summary>Everything64.dll introuvable à côté de Vitrine.</summary>
    BibliothequeAbsente,

    /// <summary>Le client a répondu par une erreur.</summary>
    Erreur,
}

public sealed class EverythingIndisponibleException(RaisonIndisponible raison, string? detail = null)
    : Exception(detail ?? raison.ToString())
{
    public RaisonIndisponible Raison { get; } = raison;
}
