using Vitrine.Coeur;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Spotlight;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Spotlight : la pastille de l'étagère, qui tient Alt+Espace. Le raccourci ouvre la barre de
/// recherche (<see cref="BarreSpotlight"/>), commune avec la barre posée sur le bureau
/// (<see cref="WidgetRecherche"/>). Allumé, il ne tient que ce raccourci.
/// </summary>
public sealed class WidgetSpotlight : IWidget, IPastille
{
    /// <summary>Loupe des maquettes, au trait (24 × 24).</summary>
    internal const string Loupe = "M10.5,4 A6.5,6.5 0 1 1 10.49,4 Z M15.5,15.5 L21,21";

    public string Id => "spotlight";
    public string Nom => "Spotlight";
    public bool AllumeParDefaut => true;

    public string? Icone => Loupe;
    public string? Raccourci { get; private set; } = "Alt+Espace";

    /// <summary>La taille de la barre d'Alt+Espace (clic droit sur la pastille de l'étagère).</summary>
    public IReadOnlyList<Reglage> Reglages => ReglagesSpotlight.Tous;

    public void Allumer(ContexteWidget contexte)
    {
        var (barre, jeton) = BarreSpotlight.Prendre(contexte);
        contexte.Garder(jeton);

        var options = contexte.Lire<OptionsSpotlight>();
        Raccourci raccourci;
        try
        {
            raccourci = Coeur.Raccourci.Lire(options.Raccourci);
        }
        catch (FormatException e)
        {
            contexte.Journaliser($"{e.Message} : Alt+Espace à la place");
            raccourci = Coeur.Raccourci.Lire("Alt+Espace");
        }
        Raccourci = raccourci.ToString();
        contexte.Raccourci(raccourci, () => barre.Basculer(contexte));
    }

    public void Eteindre()
    {
        // La barre est rendue par le contexte (jeton confié à l'allumage).
    }
}
