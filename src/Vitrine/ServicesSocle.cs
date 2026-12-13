using System.Windows.Threading;
using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine;

/// <summary>Ce que l'app fournit aux widgets (voir <see cref="IServicesSocle"/>).</summary>
internal sealed class ServicesSocle(Journal journal, Raccourcis raccourcis, Dispatcher interfaceUtilisateur) : IServicesSocle
{
    public Journal Journal => journal;

    public IDisposable? InscrireRaccourci(Raccourci raccourci, Action action) => raccourcis.Inscrire(raccourci, action);

    public void SurInterface(Action action) => interfaceUtilisateur.BeginInvoke(action);

    /// <summary>Branché par l'app une fois le panneau de réglages prêt.</summary>
    public Action<string>? Reglages { get; set; }

    public void OuvrirReglages(string id) => interfaceUtilisateur.BeginInvoke(() => Reglages?.Invoke(id));
}
