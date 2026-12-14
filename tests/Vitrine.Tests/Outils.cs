using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

/// <summary>
/// Dossier propre à un test, sous le dossier temporaire du système, effacé à la fin. Plusieurs
/// fils lancent les tests en même temps sur la même machine : rien n'est partagé.
/// </summary>
public sealed class DossierTemporaire : IDisposable
{
    public DossierTemporaire() => Directory.CreateDirectory(Chemin);

    public string Chemin { get; } = Path.Combine(Path.GetTempPath(), "vitrine-tests", Guid.NewGuid().ToString("N"));

    public Chemins Chemins => new(Chemin);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Chemin, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }
}

public sealed class ServicesFactices(Journal journal) : IServicesSocle
{
    public Journal Journal => journal;
    public HashSet<Raccourci> Pris { get; } = [];
    public HashSet<Raccourci> PrisAilleurs { get; } = [];

    public IDisposable? InscrireRaccourci(Raccourci raccourci, Action action)
    {
        if (PrisAilleurs.Contains(raccourci) || !Pris.Add(raccourci)) return null;
        return new Rendu(() => Pris.Remove(raccourci));
    }

    public void SurInterface(Action action) => action();

    public List<string> PanneauxOuverts { get; } = [];

    public void OuvrirReglages(string id) => PanneauxOuverts.Add(id);

    private sealed class Rendu(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}

/// <summary>Une ressource qui sait si elle a été libérée (fenêtre, minuterie…).</summary>
public sealed class Ressource : IDisposable
{
    public bool Liberee { get; private set; }
    public void Dispose() => Liberee = true;
}

/// <summary>Widget d'essai : retient ce que le socle lui fait.</summary>
public class WidgetFactice : IWidget
{
    public WidgetFactice() : this("factice", "Factice") { }

    public WidgetFactice(string id, string nom, bool allumeParDefaut = false)
    {
        Id = id;
        Nom = nom;
        AllumeParDefaut = allumeParDefaut;
    }

    public string Id { get; }
    public string Nom { get; }
    public bool AllumeParDefaut { get; }
    public bool AfficheEnPremier { get; init; }
    public int Allumages { get; private set; }
    public int Extinctions { get; private set; }
    public ContexteWidget? Contexte { get; private set; }
    public Ressource? Fenetre { get; private set; }
    public Raccourci? RaccourciVoulu { get; init; }
    public bool EchoueALAllumage { get; init; }
    public IReadOnlyList<Reglage> ReglagesDeclares { get; init; } = [];
    public IReadOnlyList<Reglage> Reglages => ReglagesDeclares;

    public void Allumer(ContexteWidget contexte)
    {
        Allumages++;
        Contexte = contexte;
        Fenetre = contexte.Garder(new Ressource());
        if (RaccourciVoulu is not null) contexte.Raccourci(RaccourciVoulu, () => { });
        if (EchoueALAllumage) throw new InvalidOperationException("panne d'essai");
    }

    public void Eteindre() => Extinctions++;
}
