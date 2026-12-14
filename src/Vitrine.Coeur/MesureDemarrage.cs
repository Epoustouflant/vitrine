using System.Globalization;

namespace Vitrine.Coeur;

/// <summary>
/// Les temps d'un lancement, notés au journal : ouverture de session (null si inconnue ou si
/// Vitrine n'a pas été lancée par la tâche d'ouverture de session), démarrage du processus, socle
/// prêt (réglages lus, verrou pris), premiers widgets à l'écran (<see cref="Modules.IWidget.AfficheEnPremier"/>),
/// puis tous les widgets.
/// </summary>
public sealed record MesureDemarrage(DateTimeOffset? Session, DateTimeOffset Lancee, DateTimeOffset Prete,
    DateTimeOffset Affichee, DateTimeOffset Tous)
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private static string S(TimeSpan duree) =>
        Math.Round(duree.TotalSeconds, 2, MidpointRounding.AwayFromZero).ToString("0.00", Francais) + " s";

    public string Texte()
    {
        if (Session is { } session)
            return $"affichée {S(Affichee - session)} après l'ouverture de session (lancée par Windows à {S(Lancee - session)}, "
                + $"prête {S(Prete - Lancee)} plus tard, premiers widgets {S(Affichee - Prete)} après) ; "
                + $"tous les widgets à {S(Tous - session)}";
        return $"affichée {S(Affichee - Lancee)} après son lancement (prête à {S(Prete - Lancee)}) ; "
            + $"tous les widgets à {S(Tous - Lancee)}";
    }
}
