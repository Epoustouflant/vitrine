namespace Vitrine.Coeur.Placement;

/// <summary>Ce qu'est une fenêtre visible, vue d'un widget posé sur le bureau.</summary>
public enum GenreFenetre
{
    /// <summary>Fenêtre d'une application : les widgets passent dessous.</summary>
    Ordinaire,

    /// <summary>Widget rattaché au bureau.</summary>
    Widget,

    /// <summary>Le bureau de Windows (icônes et papier peint).</summary>
    Bureau,
}

/// <summary>Une fenêtre dans l'empilement.</summary>
public readonly record struct FenetreEmpilee(nint Hwnd, GenreFenetre Genre);

/// <summary>
/// Le rang des widgets dans l'empilement des fenêtres, donné de la plus haute à la plus basse. Leur
/// place est entre la plus basse des fenêtres ordinaires et le bureau. Après Win+D, le bureau est
/// lui-même devant les fenêtres : celles qui sont sous lui ne comptent pas.
/// </summary>
public static class RangBureau
{
    /// <summary>La fenêtre juste sous laquelle ranger un widget ; 0 si aucune n'est au-dessus du bureau.</summary>
    public static nint PlusBasseOrdinaire(IEnumerable<FenetreEmpilee> pile) =>
        AuDessusDuBureau(pile).LastOrDefault(f => f.Genre == GenreFenetre.Ordinaire).Hwnd;

    /// <summary>Vrai si le widget est passé devant une fenêtre ordinaire (hors Win+D).</summary>
    public static bool PasseDevant(nint widget, IEnumerable<FenetreEmpilee> pile) =>
        AuDessusDuBureau(pile).SkipWhile(f => f.Hwnd != widget).Any(f => f.Genre == GenreFenetre.Ordinaire);

    private static IEnumerable<FenetreEmpilee> AuDessusDuBureau(IEnumerable<FenetreEmpilee> pile) =>
        pile.TakeWhile(f => f.Genre != GenreFenetre.Bureau);
}
