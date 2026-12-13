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

/// <summary>Les trois tailles de la barre de Spotlight.</summary>
public enum TailleBarre { Petite, Moyenne, Grande }

/// <summary>
/// Réglages de Spotlight, déclarés par ses deux widgets (pastille et barre posée) : chacun a les
/// siens, et la barre ouverte depuis l'un prend la taille de celui-ci.
/// </summary>
public static class ReglagesSpotlight
{
    public static readonly Modules.ReglageChoix Taille = new("taille", "Taille de la barre", Modules.Groupes.Taille,
        [new Modules.Option("petite", "Petite"), new Modules.Option("moyenne", "Moyenne"), new Modules.Option("grande", "Grande")],
        "moyenne");

    public static IReadOnlyList<Modules.Reglage> Tous => [Taille];

    public static TailleBarre TailleDe(string valeur) => valeur switch
    {
        "petite" => TailleBarre.Petite,
        "grande" => TailleBarre.Grande,
        _ => TailleBarre.Moyenne,
    };
}

public static class TaillesBarre
{
    /// <summary>
    /// Facteur appliqué aux mesures de la maquette (barre de 740 px, saisie en 30 px), en pixels
    /// logiques : Windows y ajoute l'échelle de l'écran. Moyenne : 592 px de large.
    /// </summary>
    public static double Facteur(TailleBarre taille) => taille switch
    {
        TailleBarre.Petite => 0.65,
        TailleBarre.Grande => 1.0,
        _ => 0.8,
    };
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
