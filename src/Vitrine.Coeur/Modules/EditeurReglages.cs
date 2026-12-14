using System.Text.Json.Nodes;

namespace Vitrine.Coeur.Modules;

/// <summary>
/// Des réglages pour le panneau, rangés par clé dans un objet JSON des réglages de Vitrine : ceux
/// d'un élément qui n'est pas un widget (l'étagère, <see cref="Etagere"/>). La plaque y suit la
/// même règle que celle des widgets : le flou mis ou ramené à 0 reprend l'opacité qui va avec.
/// </summary>
public sealed class EditeurReglages(
    string nom, string aideParDefaut, IReadOnlyList<Reglage> reglages,
    Func<JsonObject?> lire, Action<JsonObject?> ecrire, Action enregistrer) : IEditeurReglages
{
    /// <summary>La plaque de l'étagère de verre, retenue dans <see cref="ReglagesVitrine.Etagere"/>.</summary>
    public static EditeurReglages Etagere(MagasinReglages magasin) => new(
        "Étagère", "Remettre la plaque de l'étagère à sa valeur de départ", Plaque.Reglages,
        () => magasin.Actuels.Etagere, v => magasin.Actuels.Etagere = v, magasin.Enregistrer);

    public string Nom => nom;
    public string AideParDefaut => aideParDefaut;
    public IReadOnlyList<Reglage> Reglages => reglages;

    /// <summary>Un réglage vient de changer.</summary>
    public event Action<Reglage>? Change;

    public T Valeur<T>(Reglage<T> reglage) where T : notnull => reglage.Lire(lire()?[reglage.Cle]);

    public void Changer<T>(Reglage<T> reglage, T valeur, bool enregistrer_ = true) where T : notnull
    {
        var avant = Valeur(reglage);
        var objet = lire() ?? new JsonObject();
        objet[reglage.Cle] = reglage.Ecrire(valeur);
        ecrire(objet);
        if (enregistrer_) enregistrer();
        if (EqualityComparer<T>.Default.Equals(avant, Valeur(reglage))) return;
        Change?.Invoke(reglage);
        if (ReferenceEquals(reglage, Plaque.Flou) && reglages.Contains(Plaque.Opacite)
            && Plaque.OpaciteApresFlou(Convert.ToDouble(avant), Valeur(Plaque.Flou)) is { } opacite)
            Changer(Plaque.Opacite, opacite, enregistrer_);
    }

    public void Enregistrer() => enregistrer();

    public void ToutParDefaut()
    {
        var avant = lire();
        ecrire(null);
        enregistrer();
        if (avant is null) return;
        foreach (var r in reglages.Where(r => avant.ContainsKey(r.Cle))) Change?.Invoke(r);
    }
}
