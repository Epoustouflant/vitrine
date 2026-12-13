namespace Vitrine.Coeur.Spotlight;

/// <summary>Un résultat ouvert depuis Spotlight, et quand.</summary>
public sealed record Recent(Resultat Resultat, DateTime Quand);

/// <summary>Options de Spotlight, retenues dans les réglages de Vitrine.</summary>
public sealed class OptionsSpotlight
{
    /// <summary>Raccourci qui ouvre la barre.</summary>
    public string Raccourci { get; set; } = "Alt+Espace";

    public List<Recent> Recents { get; set; } = [];
}

/// <summary>
/// Les derniers résultats ouverts depuis Vitrine (pas l'historique de Windows), affichés quand
/// rien n'est tapé. Le plus récent d'abord, sans doublon.
/// </summary>
public sealed class Recents(IEnumerable<Recent>? depart = null, int max = 8)
{
    public const string Groupe = "Ouverts récemment";

    private readonly List<Recent> _liste = (depart ?? []).Take(max).ToList();

    public IReadOnlyList<Recent> Liste => _liste;

    public void Noter(Resultat resultat, DateTime quand)
    {
        _liste.RemoveAll(r => r.Resultat.Source == resultat.Source && r.Resultat.Cle == resultat.Cle);
        _liste.Insert(0, new Recent(resultat, quand));
        if (_liste.Count > max) _liste.RemoveRange(max, _liste.Count - max);
    }

    /// <summary>Les récents prêts pour la barre : un seul groupe, le moment dans la colonne de droite.</summary>
    public IReadOnlyList<Resultat> AAfficher(DateTime maintenant) =>
        _liste.Select(r => r.Resultat with { Groupe = Groupe, Info = Formats.Depuis(r.Quand, maintenant) }).ToList();
}
