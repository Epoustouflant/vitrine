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

    /// <summary>
    /// Le verrou, ou null si une autre instance le tient encore après <paramref name="attente"/>
    /// (aucune par défaut). Relancée par sa mise à jour, Vitrine attend que l'ancienne, qui se ferme
    /// aussitôt, l'ait rendu.
    /// </summary>
    public static VerrouInstance? Prendre(string nom, TimeSpan attente = default)
    {
        var mutex = new Mutex(true, nom, out var seule);
        if (seule) return new VerrouInstance(mutex);
        if (attente > TimeSpan.Zero)
        {
            try
            {
                if (mutex.WaitOne(attente)) return new VerrouInstance(mutex);
            }
            catch (AbandonedMutexException)
            {
                // L'ancienne s'est fermée sans le rendre : il est à nous.
                return new VerrouInstance(mutex);
            }
        }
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
