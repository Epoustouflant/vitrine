using System.Windows;
using System.Windows.Media;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>
/// Base d'un widget qui se pose sur le bureau : l'étagère le montre en miniature, on l'en tire
/// pour le poser (il s'allume), on l'y remet ou « Ranger » pour l'enlever (il s'éteint). Le socle
/// tient sa fenêtre, sa place, sa taille (trois crans) et « Toujours devant » ; le widget ne
/// fournit que son contenu.
///
/// Un widget qui ne se pose pas (Spotlight) implémente <see cref="IWidget"/> directement : il
/// devient une pastille de l'étagère, allumée ou non d'un clic (voir <see cref="IPastille"/>).
/// </summary>
public abstract class WidgetPose : IWidget
{
    public abstract string Id { get; }
    public abstract string Nom { get; }
    public virtual bool AllumeParDefaut => false;

    /// <summary>Ses réglages propres (voir <see cref="IWidget.Reglages"/>) ; la taille et « Toujours devant » sont au socle.</summary>
    public virtual IReadOnlyList<Reglage> Reglages => [];

    /// <summary>Taille de la plaque au cran moyen, en pixels logiques.</summary>
    public abstract Size Taille { get; }

    /// <summary>Montré sur l'étagère seulement dans une copie d'essai (<c>--instance</c>).</summary>
    public virtual bool EssaiSeulement => false;

    /// <summary>
    /// Contenu figé, pour la miniature de l'étagère et le glisser : ne lance rien, ne lit rien
    /// de coûteux. Un nouvel élément à chaque appel.
    /// </summary>
    public abstract FrameworkElement CreerApercu();

    /// <summary>Contenu vivant, créé à l'allumage ; ce qui le fait vivre est confié au contexte.</summary>
    protected abstract FrameworkElement CreerContenu(ContexteWidget contexte);

    /// <summary>Appelé juste avant l'extinction, en plus de ce que le contexte libère.</summary>
    protected virtual void AvantExtinction()
    {
    }

    internal FenetreWidget? Fenetre { get; private set; }

    public void Allumer(ContexteWidget contexte)
    {
        var fenetre = new FenetreWidget(this, CreerContenu(contexte));
        contexte.AlExtinction(() =>
        {
            fenetre.Close();
            if (Fenetre == fenetre) Fenetre = null;
        });
        // L'étagère la place et la montre (GestionnaireWidgets.Change).
        Fenetre = fenetre;
    }

    public void Eteindre() => AvantExtinction();
}

/// <summary>
/// Facultatif, pour un widget sans place sur le bureau : ce que montre sa pastille sur l'étagère
/// en plus du point allumé ou éteint.
/// </summary>
public interface IPastille
{
    /// <summary>Icône 24 × 24 en tracé (« M12 4v12… »), dessinée au trait ; null pour aucune.</summary>
    string? Icone => null;

    /// <summary>Raccourci affiché en touches (« Alt+Espace ») ; null pour aucun.</summary>
    string? Raccourci => null;
}
