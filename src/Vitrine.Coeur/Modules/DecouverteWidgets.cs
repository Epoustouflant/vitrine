using System.Reflection;

namespace Vitrine.Coeur.Modules;

/// <summary>
/// Trouve les widgets d'un assemblage : chaque classe publique, concrète, qui implémente
/// <see cref="IWidget"/> avec un constructeur sans paramètre. Ainsi un widget s'ajoute par son
/// seul dossier, sans liste commune où plusieurs fils écriraient en même temps.
/// </summary>
public static class DecouverteWidgets
{
    public static IReadOnlyList<IWidget> Trouver(Assembly assemblage) =>
        assemblage.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true }
                        && typeof(IWidget).IsAssignableFrom(t)
                        && t.GetConstructor(Type.EmptyTypes) is not null)
            .Select(t => (IWidget)Activator.CreateInstance(t)!)
            .OrderBy(w => w.Nom, StringComparer.CurrentCulture)
            .ToList();
}
