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

    public static readonly ReglageChoix Delai = new("delai", "Délai", Groupes.Affichage,
        [new Option("0.5", "0,5 s"), new Option("1", "1 s"), new Option("2", "2 s")], "1");

    public static readonly ReglageChoix Vue = new("vue", "Vue", Groupes.Affichage,
        [new Option("liste", "Liste"), new Option("icones", "Icônes")], "liste");

    /// <summary>Le nuancier des widgets (maquette bureau : un dossier, une couleur).</summary>
    public static readonly ReglageCouleur Couleur = new("couleur", "Couleur", Groupes.Couleur, "#6EB8FF");

    public static readonly IReadOnlyList<Reglage> Tous = [Nom, Ouvrir, Delai, Vue, Couleur];

    public static TimeSpan DureeDelai(string valeur) =>
        TimeSpan.FromSeconds(double.Parse(valeur, CultureInfo.InvariantCulture));

    public static OuvertureDossier OuvertureDe(string valeur) =>
        valeur == "clic" ? OuvertureDossier.Clic : OuvertureDossier.Survol;
}
