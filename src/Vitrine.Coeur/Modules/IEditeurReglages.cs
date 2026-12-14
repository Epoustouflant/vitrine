namespace Vitrine.Coeur.Modules;

/// <summary>
/// Ce que le panneau de réglages modifie : les réglages d'un widget (<see
/// cref="GestionnaireWidgets.EditeurDe"/>) ou d'un dossier du bureau. Le panneau ne sait rien d'autre.
/// </summary>
public interface IEditeurReglages
{
    /// <summary>Titre du panneau.</summary>
    string Nom { get; }

    /// <summary>Texte du bouton « Par défaut » au survol.</summary>
    string AideParDefaut { get; }

    IReadOnlyList<Reglage> Reglages { get; }

    T Valeur<T>(Reglage<T> reglage) where T : notnull;

    /// <summary>Change un réglage ; écrit le fichier sauf <paramref name="enregistrer"/> à faux (curseur qu'on glisse).</summary>
    void Changer<T>(Reglage<T> reglage, T valeur, bool enregistrer = true) where T : notnull;

    void Enregistrer();

    void ToutParDefaut();
}
