namespace Vitrine.Coeur;

/// <summary>
/// Une seule Vitrine à la fois (mutex nommé, repris de Témoin). Le nom vient de
/// <see cref="Lancement.NomVerrou"/> ; en test, un nom unique par exécution.
/// </summary>
public sealed class VerrouInstance : IDisposable
{
    private readonly Mutex _mutex;
    private bool _rendu;

    private VerrouInstance(Mutex mutex) => _mutex = mutex;

    /// <summary>Le verrou, ou null si une autre instance le tient déjà.</summary>
    public static VerrouInstance? Prendre(string nom)
    {
        var mutex = new Mutex(true, nom, out var seule);
        if (seule) return new VerrouInstance(mutex);
        mutex.Dispose();
        return null;
    }

    public void Dispose()
    {
        if (_rendu) return;
        _rendu = true;
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
