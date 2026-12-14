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
    private readonly Func<IWidget, IReadOnlyList<Reglage>> _communs;

    /// <param name="communs">Réglages que le socle ajoute à un widget (la <see cref="Plaque"/> des widgets posés).</param>
    public GestionnaireWidgets(IEnumerable<IWidget> widgets, MagasinReglages magasin, IServicesSocle services,
        Func<IWidget, IReadOnlyList<Reglage>>? communs = null)
    {
        _communs = communs ?? (_ => []);
        Widgets = widgets.ToList();
        var double_ = Widgets.GroupBy(w => w.Id).FirstOrDefault(g => g.Count() > 1);
        if (double_ is not null)
            throw new ArgumentException($"Deux widgets ont l'identifiant « {double_.Key} »");
        foreach (var w in Widgets)
        {
            var cle = Tous(w).GroupBy(r => r.Cle).FirstOrDefault(g => g.Count() > 1);
            if (cle is not null)
                throw new ArgumentException($"Le widget « {w.Id} » a deux réglages « {cle.Key} »");
        }
        _magasin = magasin;
        _services = services;
    }

    public IReadOnlyList<IWidget> Widgets { get; }

    /// <summary>Un widget vient d'être allumé ou éteint.</summary>
    public event Action<IWidget>? Change;

    /// <summary>Un réglage d'un widget vient de changer (réglages communs compris), allumé ou non.</summary>
    public event Action<string, Reglage>? ReglageChange;

    public bool EstAllume(string id) => _allumes.ContainsKey(id);

    /// <summary>Au lancement : allume les widgets laissés allumés (ou allumés par défaut).</summary>
    public void Demarrer()
    {
        DemarrerPremiers();
        DemarrerSuivants();
    }

    /// <summary>Au lancement, premier temps : les widgets à afficher en premier (<see cref="IWidget.AfficheEnPremier"/>).</summary>
    public void DemarrerPremiers() => Demarrer(premiers: true);

    /// <summary>Au lancement, second temps, une fois les premiers à l'écran : les autres widgets.</summary>
    public void DemarrerSuivants() => Demarrer(premiers: false);

    private void Demarrer(bool premiers)
    {
        foreach (var w in Widgets.Where(w => w.AfficheEnPremier == premiers))
        {
            var voulu = _magasin.Actuels.Widgets.TryGetValue(w.Id, out var r) ? r.Allume : w.AllumeParDefaut;
            if (voulu && !EstAllume(w.Id)) Lancer(w);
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

    // --- Réglages déclarés (IWidget.Reglages) et communs ---

    /// <summary>Les réglages du panneau d'un widget : les siens, puis ceux que le socle ajoute.</summary>
    public IReadOnlyList<Reglage> ReglagesDe(string id) => Tous(Trouver(id));

    private IReadOnlyList<Reglage> Tous(IWidget w) => [.. w.Reglages, .. _communs(w)];

    /// <summary>La valeur d'un réglage du widget (son défaut s'il n'a pas été changé), allumé ou non.</summary>
    public T Valeur<T>(string id, Reglage<T> reglage) where T : notnull =>
        reglage.Lire(ReglageDe(id, reglage.Cle, _magasin.Widget(id).Reglages));

    /// <summary>
    /// Change un réglage du widget, le prévient s'il est allumé, et écrit le fichier, sauf
    /// <paramref name="enregistrer"/> à faux (curseur qu'on fait glisser : <see cref="Enregistrer"/> au lâcher).
    /// </summary>
    public void Changer<T>(string id, Reglage<T> reglage, T valeur, bool enregistrer = true) where T : notnull
    {
        var reglages = _magasin.Widget(id).Reglages ??= [];
        var avant = reglage.Lire(ReglageDe(id, reglage.Cle, reglages));
        reglages[reglage.Cle] = reglage.Ecrire(valeur);
        if (enregistrer) _magasin.Enregistrer();
        if (EqualityComparer<T>.Default.Equals(avant, reglage.Lire(reglages[reglage.Cle]))) return;
        Prevenir(id, [reglage]);
        // Le flou mis ou retiré change le verre : l'opacité reprend celle qui va avec (Plaque.OpaciteDe).
        if (ReferenceEquals(reglage, Plaque.Flou) && ReglagesDe(id).Contains(Plaque.Opacite)
            && Plaque.OpaciteDe(Convert.ToDouble(avant)) != Plaque.OpaciteDe(Valeur(id, Plaque.Flou)))
            Changer(id, Plaque.Opacite, Plaque.OpaciteDe(Valeur(id, Plaque.Flou)), enregistrer);
    }

    /// <summary>Remet tous les réglages du widget à leur défaut.</summary>
    public void ToutParDefaut(string id)
    {
        var tous = ReglagesDe(id);
        var reglages = _magasin.Widget(id).Reglages;
        _magasin.Widget(id).Reglages = null;
        _magasin.Enregistrer();
        if (reglages is not null) Prevenir(id, tous.Where(r => reglages.ContainsKey(r.Cle)).ToList());
    }

    /// <summary>Les réglages du widget pour le panneau.</summary>
    public IEditeurReglages EditeurDe(string id) => new EditeurWidget(this, Trouver(id));

    private sealed class EditeurWidget(GestionnaireWidgets widgets, IWidget widget) : IEditeurReglages
    {
        public string Nom => widget.Nom;
        public string AideParDefaut => "Remettre tous les réglages de ce widget à leur valeur de départ";
        public IReadOnlyList<Reglage> Reglages => widgets.ReglagesDe(widget.Id);
        public T Valeur<T>(Reglage<T> reglage) where T : notnull => widgets.Valeur(widget.Id, reglage);

        public void Changer<T>(Reglage<T> reglage, T valeur, bool enregistrer = true) where T : notnull =>
            widgets.Changer(widget.Id, reglage, valeur, enregistrer);

        public void Enregistrer() => widgets.Enregistrer();
        public void ToutParDefaut() => widgets.ToutParDefaut(widget.Id);
    }

    /// <summary>Écrit le fichier de réglages (après des changements non enregistrés).</summary>
    public void Enregistrer() => _magasin.Enregistrer();

    private System.Text.Json.Nodes.JsonNode? ReglageDe(string id, string cle, System.Text.Json.Nodes.JsonObject? reglages)
    {
        if (ReglagesDe(id).All(r => r.Cle != cle))
            throw new ArgumentException($"Le widget « {id} » n'a pas de réglage « {cle} »");
        return reglages?[cle];
    }

    private void Prevenir(string id, IReadOnlyList<Reglage> changes)
    {
        var propres = Trouver(id).Reglages;
        _allumes.TryGetValue(id, out var contexte);
        foreach (var r in changes)
        {
            try
            {
                ReglageChange?.Invoke(id, r);
                if (contexte is not null && propres.Contains(r)) contexte.Prevenir(r);
            }
            catch (Exception e)
            {
                _services.Journal.Erreur(id, $"réglage « {r.Cle} »", e);
            }
        }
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
