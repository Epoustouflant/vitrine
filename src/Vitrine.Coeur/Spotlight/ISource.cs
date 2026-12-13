namespace Vitrine.Coeur.Spotlight;

/// <summary>
/// Une source de résultats de Spotlight : Everything (dossiers, fichiers), les applis du menu
/// Démarrer, et plus tard Maison, Jellyfin ou Muninn. Brancher une source ne touche pas à la barre :
/// elle déclare ses groupes (les filtres que Tab parcourt) et rend des <see cref="Resultat"/>.
///
/// <see cref="Chercher"/> est appelé sur un fil de fond, à chaque frappe ; une recherche dépassée
/// voit son jeton annulé. Une source qui ne peut pas répondre (programme fermé, serveur absent)
/// lève <see cref="SourceIndisponibleException"/> : la barre l'affiche, les autres sources répondent.
/// </summary>
public interface ISource
{
    /// <summary>Identifiant stable (« everything ») : retenu avec les récents.</summary>
    string Id { get; }

    /// <summary>Les groupes de résultats, dans l'ordre d'affichage (« Dossiers », « Fichiers »).</summary>
    IReadOnlyList<string> Groupes { get; }

    /// <summary>
    /// Au plus <see cref="Requete.Max"/> résultats par groupe ; seulement ceux du groupe
    /// <see cref="Requete.Groupe"/> s'il est donné.
    /// </summary>
    Task<IReadOnlyList<Resultat>> Chercher(Requete requete, CancellationToken jeton);

    /// <summary>Ce qu'on peut faire d'un résultat de cette source, la première action sur Entrée.</summary>
    IReadOnlyList<ActionResultat> Actions(Resultat resultat);
}

/// <param name="Texte">Ce qui est tapé, jamais vide.</param>
/// <param name="Groupe">Le filtre choisi par Tab, ou null pour tout.</param>
/// <param name="Max">Nombre de résultats voulus par groupe.</param>
public sealed record Requete(string Texte, string? Groupe, int Max);

/// <summary>Nature d'un résultat : choisit son icône.</summary>
public enum Genre
{
    Appli,
    Dossier,
    Fichier,
    Autre,
}

/// <summary>
/// Un résultat, en données seulement (il est retenu tel quel dans les récents) : ses actions
/// viennent de sa source (<see cref="ISource.Actions"/>).
/// </summary>
/// <param name="Source">Id de la source.</param>
/// <param name="Groupe">Groupe d'affichage (un des <see cref="ISource.Groupes"/>).</param>
/// <param name="Titre">Ligne principale (nom du fichier, de l'appli).</param>
/// <param name="Detail">Ligne secondaire (dossier, « Appli »).</param>
/// <param name="Cle">Ce qui désigne la chose pour la source (chemin complet, id d'appli).</param>
/// <param name="Info">Colonne de droite (taille, date), ou null.</param>
public sealed record Resultat(string Source, string Groupe, Genre Genre, string Titre, string Detail, string Cle, string? Info = null)
{
    /// <summary>Extension en majuscules (« PDF ») pour l'icône d'un fichier, sinon vide.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Extension => Genre == Genre.Fichier ? Path.GetExtension(Titre).TrimStart('.').ToUpperInvariant() : "";
}

/// <summary>Touche qui déclenche une action, la barre ayant le focus.</summary>
public enum Geste
{
    Entree,
    CtrlEntree,
    CtrlC,
}

/// <param name="Libelle">Texte court (« Ouvrir », « Afficher dans le dossier »).</param>
/// <param name="Executer">Appelé sur le fil de l'interface ; une erreur levée s'affiche dans la barre.</param>
public sealed record ActionResultat(string Libelle, Geste Geste, Action Executer);

/// <summary>
/// La source ne peut pas répondre. <see cref="Exception.Message"/> est affiché tel quel
/// (« Everything est fermé ») ; <see cref="Remede"/>, s'il est là, devient un bouton.
/// </summary>
public sealed class SourceIndisponibleException(string message, ActionResultat? remede = null) : Exception(message)
{
    public ActionResultat? Remede { get; } = remede;
}
