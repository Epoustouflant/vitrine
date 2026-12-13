using Vitrine.Coeur;

namespace Vitrine.Tests;

/// <summary>
/// Ignoré (avec sa raison) là où les mutex nommés n'existent pas : sous Linux, .NET les range dans
/// <c>/run/user/…/.dotnet/shm</c>, en lecture seule dans le bac à sable de Claude Code.
/// </summary>
public sealed class FactMutexNommeAttribute : FactAttribute
{
    public FactMutexNommeAttribute()
    {
        try
        {
            using var essai = new Mutex(false, $"Vitrine-sonde-{Guid.NewGuid():N}");
        }
        catch (IOException e)
        {
            Skip = $"Mutex nommés indisponibles ici : {e.Message}";
        }
    }
}

public class VerrouInstanceTests
{
    // Nom unique par exécution : jamais celui de la vraie Vitrine ni d'un autre fil.
    private static string NomUnique() => $"Vitrine-test-{Guid.NewGuid():N}";

    [FactMutexNomme]
    public void Une_seconde_instance_est_refusee_puis_admise_apres_la_premiere()
    {
        var nom = NomUnique();
        using (var premiere = VerrouInstance.Prendre(nom))
        {
            Assert.NotNull(premiere);
            Assert.Null(VerrouInstance.Prendre(nom));
        }
        using var apres = VerrouInstance.Prendre(nom);
        Assert.NotNull(apres);
    }

    /// <summary>Tient le verrou sur un autre fil (un mutex appartient à son fil), le rend après <paramref name="duree"/>.</summary>
    private static Thread TenirSurUnAutreFil(string nom, TimeSpan duree)
    {
        using var pris = new ManualResetEventSlim();
        var fil = new Thread(() =>
        {
            using var v = VerrouInstance.Prendre(nom);
            pris.Set();
            Thread.Sleep(duree);
        });
        fil.Start();
        pris.Wait();
        return fil;
    }

    [FactMutexNomme]
    public void Relancee_apres_une_mise_a_jour_elle_attend_que_l_ancienne_rende_le_verrou()
    {
        var nom = NomUnique();
        var ancienne = TenirSurUnAutreFil(nom, TimeSpan.FromMilliseconds(300));
        using var nouvelle = VerrouInstance.Prendre(nom, TimeSpan.FromSeconds(10));
        Assert.NotNull(nouvelle);
        ancienne.Join();
    }

    [FactMutexNomme]
    public void L_attente_a_une_limite()
    {
        var nom = NomUnique();
        var ancienne = TenirSurUnAutreFil(nom, TimeSpan.FromSeconds(2));
        Assert.Null(VerrouInstance.Prendre(nom, TimeSpan.FromMilliseconds(100)));
        ancienne.Join();
    }
}
