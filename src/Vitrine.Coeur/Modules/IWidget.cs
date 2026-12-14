namespace Vitrine.Coeur.Modules;

/// <summary>
/// Contrat d'un widget (module interne de Vitrine).
///
/// Pour en ajouter un : une classe publique, non abstraite, qui implémente cette interface, avec
/// un constructeur sans paramètre, dans son propre dossier <c>src/Vitrine/Widgets/&lt;Nom&gt;/</c>.
/// Le socle la trouve seul au lancement (<see cref="DecouverteWidgets"/>) : aucun fichier commun
/// à modifier.
///
/// Règles :
/// <list type="bullet">
/// <item>Le constructeur ne fait rien de coûteux et ne lance rien : tout commence dans
/// <see cref="Allumer"/>.</item>
/// <item>Éteint, un widget ne garde ni fenêtre, ni minuterie, ni abonnement, ni fil de fond.
/// Ce qu'il confie à <see cref="ContexteWidget.Garder"/> (et les raccourcis pris par le contexte)
/// est libéré par le socle juste après <see cref="Eteindre"/>, même s'il l'oublie.</item>
/// <item>Allumer et Eteindre sont appelés sur le fil de l'interface, jamais deux fois de suite
/// dans le même sens.</item>
/// </list>
/// </summary>
public interface IWidget
{
    /// <summary>Identifiant stable, clé de ses réglages (« spotlight »). Ne change jamais.</summary>
    string Id { get; }

    /// <summary>Nom affiché sur l'étagère (« Spotlight »).</summary>
    string Nom { get; }

    /// <summary>Allumé au premier lancement, avant tout choix de l'utilisateur.</summary>
    bool AllumeParDefaut => false;

    /// <summary>
    /// Allumé avant les autres au lancement (les dossiers) : le socle attend qu'il soit à l'écran
    /// pour allumer le reste. Son <see cref="Allumer"/> montre vite le dernier état enregistré et
    /// branche ses sources en fond.
    /// </summary>
    bool AfficheEnPremier => false;

    /// <summary>
    /// Ses réglages, montrés par le socle dans le panneau du clic droit et retenus pour lui seul.
    /// Une liste fixe, sans calcul : elle est lue même widget éteint. Valeurs : <see
    /// cref="ContexteWidget.Valeur{T}"/> ; changements : <see cref="ContexteWidget.ReglageChange"/>.
    /// </summary>
    IReadOnlyList<Reglage> Reglages => [];

    /// <summary>Démarre le widget : fenêtre, raccourcis, abonnements.</summary>
    void Allumer(ContexteWidget contexte);

    /// <summary>Arrête tout ce qu'<see cref="Allumer"/> a lancé.</summary>
    void Eteindre();
}
