namespace Vitrine.Coeur.Modules;

/// <summary>
/// Allume et éteint les widgets, et retient le choix dans les réglages. Seul point d'entrée de
/// l'étagère et de l'icône pour agir sur un widget. Appelé sur le fil de l'interface.
/// </summary>
public sealed class GestionnaireWidgets
{
    private readonly MagasinReglages _magasin;
    private readonly IServicesSocle _services;
    private readonly Dictionary<string, ContexteWidget> _allumes = [];

    public GestionnaireWidgets(IEnumerable<IWidget> widgets, MagasinReglages magasin, IServicesSocle services)
    {
        Widgets = widgets.ToList();
        var double_ = Widgets.GroupBy(w => w.Id).FirstOrDefault(g => g.Count() > 1);
        if (double_ is not null)
            throw new ArgumentException($"Deux widgets ont l'identifiant « {double_.Key} »");
        _magasin = magasin;
        _services = services;
    }

    public IReadOnlyList<IWidget> Widgets { get; }

    /// <summary>Un widget vient d'être allumé ou éteint.</summary>
    public event Action<IWidget>? Change;

    public bool EstAllume(string id) => _allumes.ContainsKey(id);

    /// <summary>Au lancement : allume les widgets laissés allumés (ou allumés par défaut).</summary>
    public void Demarrer()
    {
        foreach (var w in Widgets)
        {
            var voulu = _magasin.Actuels.Widgets.TryGetValue(w.Id, out var r) ? r.Allume : w.AllumeParDefaut;
            if (voulu) Lancer(w);
        }
    }

    /// <summary>Allume un widget et le retient allumé. Faux s'il a échoué à démarrer.</summary>
    public bool Allumer(string id)
    {
        var w = Trouver(id);
        if (!EstAllume(id) && !Lancer(w)) return false;
        Retenir(id, true);
        return true;
    }

    /// <summary>Éteint un widget et le retient éteint.</summary>
    public void Eteindre(string id)
    {
        Arreter(Trouver(id));
        Retenir(id, false);
    }

    /// <summary>À la fermeture : éteint tout sans changer les réglages.</summary>
    public void ToutEteindre()
    {
        foreach (var w in Widgets.Where(w => EstAllume(w.Id)).Reverse())
            Arreter(w);
    }

    private IWidget Trouver(string id) =>
        Widgets.FirstOrDefault(w => w.Id == id) ?? throw new ArgumentException($"Widget inconnu : {id}");

    private bool Lancer(IWidget w)
    {
        var contexte = new ContexteWidget(w.Id, _services, _magasin);
        try
        {
            w.Allumer(contexte);
        }
        catch (Exception e)
        {
            _services.Journal.Erreur(w.Id, "échec à l'allumage", e);
            contexte.Liberer();
            return false;
        }
        _allumes[w.Id] = contexte;
        // Noté allumé, même lancé par défaut : sinon une entrée créée plus tard pour ses options
        // (Allume à faux) l'éteindrait au lancement suivant.
        _magasin.Widget(w.Id).Allume = true;
        _services.Journal.Ecrire(w.Id, "allumé");
        Change?.Invoke(w);
        return true;
    }

    private void Arreter(IWidget w)
    {
        if (!_allumes.Remove(w.Id, out var contexte)) return;
        try
        {
            w.Eteindre();
        }
        catch (Exception e)
        {
            _services.Journal.Erreur(w.Id, "échec à l'extinction", e);
        }
        contexte.Liberer();
        _services.Journal.Ecrire(w.Id, "éteint");
        Change?.Invoke(w);
    }

    private void Retenir(string id, bool allume)
    {
        _magasin.Widget(id).Allume = allume;
        _magasin.Enregistrer();
    }
}
