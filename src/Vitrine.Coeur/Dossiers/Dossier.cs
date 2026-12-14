using System.Text.Json.Nodes;
using Vitrine.Coeur.Placement;

namespace Vitrine.Coeur.Dossiers;

/// <summary>
/// Un dossier du bureau (une « case ») : son nom, les icônes qu'il range, dans l'ordre, ses
/// réglages (<see cref="ReglagesDossier"/>) et sa place. Source Bureau : les fichiers restent sur le
/// Bureau, le dossier ne retient que leur chemin.
/// </summary>
public sealed class Dossier
{
    /// <summary>Identifiant stable (« arrivees », « d3 »).</summary>
    public string Id { get; set; } = "";

    public string Nom { get; set; } = "";

    /// <summary>Chemins complets des icônes rangées, dans l'ordre de la liste.</summary>
    public List<string> Elements { get; set; } = [];

    /// <summary>Valeurs choisies des réglages du dossier, par clé (absent : défaut).</summary>
    public JsonObject? Reglages { get; set; }

    /// <summary>Où le dossier est posé ; null : place par défaut, calculée à l'affichage.</summary>
    public Ancrage? Place { get; set; }
}

/// <summary>Ce que le module des dossiers retient entre deux lancements (ses options).</summary>
public sealed class EtatDossiers
{
    public List<Dossier> Dossiers { get; set; } = [];
}
