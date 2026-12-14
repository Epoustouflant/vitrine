using System.Globalization;
using Vitrine.Coeur.Modules;

namespace Vitrine.Coeur.Dossiers;

/// <summary>
/// Les réglages d'un dossier (clic droit sur sa chemise), retenus dans <see cref="Dossier.Reglages"/>.
/// Même panneau que les widgets. Le nom est à part : il vit dans <see cref="Dossier.Nom"/>.
/// </summary>
public static class ReglagesDossier
{
    public static readonly ReglageTexte Nom = new("nom", "Nom", "Dossier", "Dossier", longueurMax: 24);

    public static readonly ReglageChoix Ouvrir = new("ouvrir", "Ouvrir", Groupes.Affichage,
        [new Option("survol", "Au survol"), new Option("clic", "Au clic")], "survol");

    /// <summary>Attente avant le déroulé au survol (Léo, 2026-12-14 : 0,3 s, réglable de 0,1 à 0,5 s).</summary>
    public static readonly ReglageChoix Delai = new("delai", "Délai", Groupes.Affichage,
        [new Option("0.1", "0,1"), new Option("0.2", "0,2"), new Option("0.3", "0,3"), new Option("0.4", "0,4"), new Option("0.5", "0,5 s")], "0.3");

    /// <summary>En icônes par défaut (Léo, 2026-12-14).</summary>
    public static readonly ReglageChoix Vue = new("vue", "Vue", Groupes.Affichage,
        [new Option("icones", "Icônes"), new Option("liste", "Liste")], "icones");

    /// <summary>Le nuancier des widgets (maquette bureau : un dossier, une couleur).</summary>
    public static readonly ReglageCouleur Couleur = new("couleur", "Couleur", Groupes.Couleur, "#6EB8FF");

    /// <summary>
    /// Les réglages du panneau d'un dossier : les siens, puis le flou et l'opacité de la plaque des
    /// widgets (<see cref="Plaque"/>, mêmes clés, mêmes bornes, mêmes défauts), appliqués à la
    /// chemise et à sa liste. La teinte, elle, est la couleur du dossier.
    /// </summary>
    public static readonly IReadOnlyList<Reglage> Tous = [Nom, Ouvrir, Delai, Vue, Couleur, Plaque.Flou, Plaque.Opacite];

    public static TimeSpan DureeDelai(string valeur) =>
        TimeSpan.FromSeconds(double.Parse(valeur, CultureInfo.InvariantCulture));

    public static OuvertureDossier OuvertureDe(string valeur) =>
        valeur == "clic" ? OuvertureDossier.Clic : OuvertureDossier.Survol;
}
