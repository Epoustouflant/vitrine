namespace Vitrine.Coeur.Dossiers;

/// <summary>Comment un dossier fermé déroule sa liste.</summary>
public enum OuvertureDossier { Survol, Clic }

public enum EtatDeroulement
{
    /// <summary>Liste repliée.</summary>
    Ferme,

    /// <summary>La souris est sur le dossier : la liste se déroulera au bout du délai.</summary>
    Attente,

    /// <summary>Liste déroulée.</summary>
    Ouvert,
}

/// <summary>
/// Le déroulé d'un dossier, sans minuterie : l'affichage dit où est la souris (sur la chemise ou
/// sur sa liste : c'est tout un) et appelle <see cref="Avancer"/> à l'<see cref="Echeance"/>. Au
/// survol, la liste se déroule après le délai ; un clic l'ouvre tout de suite (un second la
/// referme) ; elle se referme <see cref="Fermeture"/> après le départ de la souris.
/// </summary>
public sealed class Deroulement(OuvertureDossier ouverture, TimeSpan delai)
{
    public static readonly TimeSpan Fermeture = TimeSpan.FromSeconds(0.3);

    public OuvertureDossier Ouverture { get; set; } = ouverture;
    public TimeSpan Delai { get; set; } = delai;

    public EtatDeroulement Etat { get; private set; }

    /// <summary>Quand appeler <see cref="Avancer"/> ; null : rien de prévu.</summary>
    public DateTime? Echeance { get; private set; }

    /// <summary>La souris est sur le dossier.</summary>
    public bool Survole { get; private set; }

    /// <summary>L'état a changé.</summary>
    public event Action? Change;

    public void Entrer(DateTime maintenant)
    {
        Survole = true;
        switch (Etat)
        {
            case EtatDeroulement.Ferme when Ouverture == OuvertureDossier.Survol:
                Passer(EtatDeroulement.Attente, maintenant + Delai);
                return;
            case EtatDeroulement.Ouvert:
                Echeance = null; // revenue à temps : la liste reste
                break;
        }
    }

    public void Sortir(DateTime maintenant)
    {
        Survole = false;
        switch (Etat)
        {
            case EtatDeroulement.Attente:
                Passer(EtatDeroulement.Ferme, null);
                return;
            case EtatDeroulement.Ouvert:
                Echeance = maintenant + Fermeture;
                break;
        }
    }

    public void Cliquer()
    {
        if (Etat == EtatDeroulement.Ouvert) Passer(EtatDeroulement.Ferme, null);
        else Passer(EtatDeroulement.Ouvert, null);
    }

    /// <summary>Replie la liste (icône ouverte, dossier qu'on déplace…).</summary>
    public void Fermer() => Passer(EtatDeroulement.Ferme, null);

    public void Avancer(DateTime maintenant)
    {
        if (Echeance is not { } echeance || maintenant < echeance) return;
        if (Etat == EtatDeroulement.Attente) Passer(EtatDeroulement.Ouvert, null);
        else if (Etat == EtatDeroulement.Ouvert) Passer(EtatDeroulement.Ferme, null);
    }

    private void Passer(EtatDeroulement etat, DateTime? echeance)
    {
        Echeance = echeance;
        if (Etat == etat) return;
        Etat = etat;
        Change?.Invoke();
    }
}
