namespace Vitrine.Coeur.Modules;

/// <summary>
/// Ce que l'app (WPF, Windows) fournit aux widgets à travers leur <see cref="ContexteWidget"/>.
/// En test : une version factice.
/// </summary>
public interface IServicesSocle
{
    Journal Journal { get; }

    /// <summary>Inscrit un raccourci global ; null s'il est déjà pris par une autre app.</summary>
    IDisposable? InscrireRaccourci(Raccourci raccourci, Action action);

    /// <summary>Exécute l'action sur le fil de l'interface (depuis un fil de fond).</summary>
    void SurInterface(Action action);

    /// <summary>Ouvre le panneau de réglages du widget, près de la souris.</summary>
    void OuvrirReglages(string id);
}
