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
}
