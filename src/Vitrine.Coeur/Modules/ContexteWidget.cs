using System.Text.Json;

namespace Vitrine.Coeur.Modules;

/// <summary>
/// Ce que le socle donne à un widget allumé : ses réglages, le journal, les raccourcis globaux, et
/// une portée qui libère à l'extinction tout ce qu'on lui a confié. Un contexte neuf à chaque
/// allumage ; après l'extinction, il ne sert plus.
/// </summary>
public sealed class ContexteWidget
{
    private readonly IServicesSocle _services;
    private readonly MagasinReglages _magasin;
    private readonly List<IDisposable> _gardes = [];

    internal ContexteWidget(string id, IServicesSocle services, MagasinReglages magasin)
    {
        Id = id;
        _services = services;
        _magasin = magasin;
    }

    public string Id { get; }

    /// <summary>Vrai une fois le widget éteint : le contexte ne sert plus.</summary>
    public bool Libere { get; private set; }

    public void Journaliser(string texte) => _services.Journal.Ecrire(Id, texte);

    public void SurInterface(Action action) => _services.SurInterface(action);

    /// <summary>
    /// Confie une ressource (fenêtre, minuterie, abonnement…) : elle sera libérée à l'extinction,
    /// dans l'ordre inverse. Confiée après l'extinction, elle est libérée aussitôt.
    /// </summary>
    public T Garder<T>(T ressource) where T : IDisposable
    {
        if (Libere)
        {
            Journaliser("ressource confiée après l'extinction, libérée aussitôt");
            ressource.Dispose();
        }
        else
        {
            _gardes.Add(ressource);
        }
        return ressource;
    }

    /// <summary>Confie une action de nettoyage, appelée à l'extinction.</summary>
    public void AlExtinction(Action action) => Garder(new Nettoyage(action));

    /// <summary>
    /// Prend un raccourci global, rendu à l'extinction. Faux (et noté au journal) s'il est déjà
    /// pris par une autre app.
    /// </summary>
    public bool Raccourci(Raccourci raccourci, Action action)
    {
        var inscription = _services.InscrireRaccourci(raccourci, action);
        if (inscription is null)
        {
            Journaliser($"raccourci {raccourci} déjà pris par une autre app");
            return false;
        }
        Garder(inscription);
        return true;
    }

    /// <summary>Les options propres au widget (un objet neuf s'il n'en a pas encore).</summary>
    public T Lire<T>() where T : new()
    {
        var options = _magasin.Widget(Id).Options;
        if (options is null) return new T();
        try
        {
            return options.Deserialize<T>(MagasinReglages.Json) ?? new T();
        }
        catch (JsonException e)
        {
            _services.Journal.Erreur(Id, "options illisibles, valeurs par défaut", e);
            return new T();
        }
    }

    /// <summary>Retient les options du widget et écrit le fichier de réglages.</summary>
    public void Enregistrer<T>(T options)
    {
        _magasin.Widget(Id).Options = JsonSerializer.SerializeToNode(options, MagasinReglages.Json)?.AsObject();
        _magasin.Enregistrer();
    }

    /// <summary>La valeur d'un de ses réglages déclarés (<see cref="IWidget.Reglages"/>).</summary>
    public T Valeur<T>(Reglage<T> reglage) where T : notnull => reglage.Lire(_magasin.ValeursDe(Id, reglage)?[reglage.Cle]);

    /// <summary>
    /// Un de ses réglages vient de changer (panneau du clic droit) : le widget relit sa valeur et
    /// s'actualise. Appelé sur le fil de l'interface ; plus jamais après l'extinction.
    /// </summary>
    public event Action<Reglage>? ReglageChange;

    /// <summary>Ouvre le panneau de réglages du widget (depuis un clic droit sur sa propre fenêtre).</summary>
    public void OuvrirReglages() => _services.OuvrirReglages(Id);

    internal void Prevenir(Reglage reglage)
    {
        if (!Libere) ReglageChange?.Invoke(reglage);
    }

    internal void Liberer()
    {
        if (Libere) return;
        Libere = true;
        for (var i = _gardes.Count - 1; i >= 0; i--)
        {
            try
            {
                _gardes[i].Dispose();
            }
            catch (Exception e)
            {
                _services.Journal.Erreur(Id, "libération", e);
            }
        }
        _gardes.Clear();
        ReglageChange = null;
    }

    private sealed class Nettoyage(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}
