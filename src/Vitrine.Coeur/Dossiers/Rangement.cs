namespace Vitrine.Coeur.Dossiers;

/// <summary>
/// Quelle icône du Bureau va dans quel dossier. Les icônes sont désignées par leur chemin complet
/// (Bureau de l'utilisateur et Bureau public réunis), comparé sans la casse comme le fait Windows.
/// Une icône est dans un seul dossier ; une icône du Bureau que Vitrine ne connaît pas va dans
/// <see cref="Arrivees"/>, qui existe toujours. Rien ne touche aux fichiers.
/// </summary>
public sealed class Rangement
{
    public const string IdArrivees = "arrivees";
    public const string NomArrivees = "Arrivées";

    private static readonly StringComparer Chemins = StringComparer.OrdinalIgnoreCase;
    private readonly EtatDossiers _etat;

    public Rangement(EtatDossiers etat)
    {
        _etat = etat;
        _etat.Dossiers ??= [];
        // Un état relu peut être abîmé : chaque icône ne garde que sa première place.
        var vues = new HashSet<string>(Chemins);
        foreach (var d in _etat.Dossiers)
        {
            d.Elements ??= [];
            d.Elements = d.Elements.Where(e => !string.IsNullOrEmpty(e) && vues.Add(e)).ToList();
        }
        if (_etat.Dossiers.All(d => d.Id != IdArrivees))
            _etat.Dossiers.Add(new Dossier { Id = IdArrivees, Nom = NomArrivees });
    }

    public IReadOnlyList<Dossier> Dossiers => _etat.Dossiers;

    public Dossier Arrivees => _etat.Dossiers.First(d => d.Id == IdArrivees);

    /// <summary>Le dossier qui range cette icône, ou null.</summary>
    public Dossier? DossierDe(string chemin) =>
        _etat.Dossiers.FirstOrDefault(d => d.Elements.Contains(chemin, Chemins));

    public Dossier Trouver(string id) =>
        _etat.Dossiers.FirstOrDefault(d => d.Id == id) ?? throw new ArgumentException($"Dossier inconnu : {id}");

    /// <summary>
    /// Met les dossiers d'accord avec les icônes présentes sur le Bureau : une icône disparue
    /// quitte son dossier, une nouvelle va à la fin d'Arrivées (par ordre alphabétique quand il y
    /// en a plusieurs). Vrai si quelque chose a changé.
    /// </summary>
    public bool Accorder(IEnumerable<string> presents)
    {
        var ensemble = new HashSet<string>(presents, Chemins);
        var change = false;
        foreach (var d in _etat.Dossiers)
            change |= d.Elements.RemoveAll(e => !ensemble.Contains(e)) > 0;
        var ranges = new HashSet<string>(_etat.Dossiers.SelectMany(d => d.Elements), Chemins);
        var nouveaux = ensemble.Where(e => !ranges.Contains(e))
            .OrderBy(e => NomAffiche(e), StringComparer.CurrentCultureIgnoreCase).ToList();
        Arrivees.Elements.AddRange(nouveaux);
        return change || nouveaux.Count > 0;
    }

    /// <summary>Une icône vient d'apparaître sur le Bureau. Faux si elle était déjà rangée.</summary>
    public bool Arrivee(string chemin)
    {
        if (DossierDe(chemin) is not null) return false;
        Arrivees.Elements.Add(chemin);
        return true;
    }

    /// <summary>Une icône a quitté le Bureau. Faux si elle n'était dans aucun dossier.</summary>
    public bool Disparu(string chemin)
    {
        if (DossierDe(chemin) is not { } d) return false;
        d.Elements.RemoveAll(e => Chemins.Equals(e, chemin));
        return true;
    }

    /// <summary>Une icône a été renommée : elle garde son dossier et sa place.</summary>
    public bool Renomme(string ancien, string nouveau)
    {
        if (DossierDe(ancien) is not { } d) return Arrivee(nouveau);
        if (DossierDe(nouveau) is not null && !Chemins.Equals(ancien, nouveau)) return Disparu(ancien);
        var i = d.Elements.FindIndex(e => Chemins.Equals(e, ancien));
        d.Elements[i] = nouveau;
        return true;
    }

    /// <summary>Range l'icône dans ce dossier, à cette place (à la fin par défaut).</summary>
    public void Deplacer(string chemin, string idDossier, int? index = null)
    {
        var cible = Trouver(idDossier);
        if (DossierDe(chemin) is { } avant)
        {
            var i = avant.Elements.FindIndex(e => Chemins.Equals(e, chemin));
            chemin = avant.Elements[i];
            avant.Elements.RemoveAt(i);
        }
        var place = Math.Clamp(index ?? cible.Elements.Count, 0, cible.Elements.Count);
        cible.Elements.Insert(place, chemin);
    }

    /// <summary>Sort l'icône de son dossier : elle retourne à la fin d'Arrivées.</summary>
    public void Retirer(string chemin) => Deplacer(chemin, IdArrivees);

    /// <summary>Un nouveau dossier vide, placé après les autres (avant Arrivées).</summary>
    public Dossier Creer(string nom)
    {
        var n = 1;
        while (_etat.Dossiers.Any(d => d.Id == $"d{n}")) n++;
        var dossier = new Dossier { Id = $"d{n}", Nom = nom };
        _etat.Dossiers.Insert(_etat.Dossiers.FindIndex(d => d.Id == IdArrivees), dossier);
        return dossier;
    }

    /// <summary>Supprime le dossier ; ses icônes retournent dans Arrivées. Arrivées ne se supprime pas.</summary>
    public void Supprimer(string id)
    {
        if (id == IdArrivees) return;
        var dossier = Trouver(id);
        _etat.Dossiers.Remove(dossier);
        Arrivees.Elements.AddRange(dossier.Elements);
    }

    /// <summary>Le nom d'une icône comme sur le Bureau : sans « .lnk » ni « .url ».</summary>
    public static string NomAffiche(string chemin)
    {
        if (IconesSysteme.Nom(chemin) is { } systeme) return systeme;
        var nom = NomFichier(chemin);
        var ext = Path.GetExtension(nom);
        return ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || ext.Equals(".url", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileNameWithoutExtension(nom)
            : nom;
    }

    /// <summary>Le dernier élément du chemin (séparateurs de Windows, même hors de Windows).</summary>
    public static string NomFichier(string chemin)
    {
        var net = chemin.TrimEnd('\\', '/');
        return net[(net.LastIndexOfAny(['\\', '/']) + 1)..];
    }
}
