using System.Text.Json.Nodes;
using Vitrine.Coeur.Modules;

namespace Vitrine.Coeur.Dossiers;

/// <summary>
/// Les réglages d'un dossier pour le panneau (<see cref="ReglagesDossier"/>) : retenus dans le
/// dossier, écrits par <paramref name="enregistrer"/>. Le réglage « Nom » est le nom du dossier.
/// </summary>
public sealed class EditeurDossier(Dossier dossier, Action enregistrer) : IEditeurReglages
{
    public Dossier Dossier => dossier;
    public string Nom => dossier.Nom;
    public string AideParDefaut => "Remettre les réglages de ce dossier à leur valeur de départ (le nom reste)";
    public IReadOnlyList<Reglage> Reglages => ReglagesDossier.Tous;

    /// <summary>Un réglage vient de changer (nom compris).</summary>
    public event Action<Reglage>? Change;

    public T Valeur<T>(Reglage<T> reglage) where T : notnull
    {
        if (ReferenceEquals(reglage, ReglagesDossier.Nom)) return (T)(object)dossier.Nom;
        return reglage.Lire(dossier.Reglages?[reglage.Cle]);
    }

    public void Changer<T>(Reglage<T> reglage, T valeur, bool enregistrer_ = true) where T : notnull
    {
        var avant = Valeur(reglage);
        if (ReferenceEquals(reglage, ReglagesDossier.Nom))
        {
            var nom = ((string)(object)valeur).Trim();
            if (nom.Length == 0) return;
            dossier.Nom = ReglagesDossier.Nom.Corriger(nom);
        }
        else
        {
            (dossier.Reglages ??= new JsonObject())[reglage.Cle] = reglage.Ecrire(valeur);
        }
        if (enregistrer_) enregistrer();
        if (EqualityComparer<T>.Default.Equals(avant, Valeur(reglage))) return;
        Change?.Invoke(reglage);
        // Comme pour un widget (GestionnaireWidgets.Changer) : le flou change le verre, l'opacité
        // reprend celle qui va avec.
        if (ReferenceEquals(reglage, Plaque.Flou))
            Changer(Plaque.Opacite, Plaque.OpaciteDe(Valeur(Plaque.Flou)), enregistrer_);
    }

    public void Enregistrer() => enregistrer();

    public void ToutParDefaut()
    {
        var avant = dossier.Reglages;
        dossier.Reglages = null;
        enregistrer();
        if (avant is null) return;
        foreach (var r in Reglages.Where(r => avant.ContainsKey(r.Cle))) Change?.Invoke(r);
    }
}
