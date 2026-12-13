namespace Vitrine.Coeur;

public enum PhaseMiseAJour { Attente, Recherche, Telechargement }

/// <summary>Ligne de la mise à jour dans le menu de l'icône.</summary>
public sealed record ElementMenu(string Texte, bool Actif);

/// <summary>Bulle de notification à montrer ; <paramref name="Alerte"/> : un échec.</summary>
public sealed record Bulle(string Titre, string Texte, bool Alerte);

/// <summary>
/// Où en est la mise à jour, et ce qu'en disent le menu de l'icône et les bulles. Rien ne s'installe
/// seul : une version trouvée s'annonce une fois, puis le menu propose de l'installer.
/// </summary>
public sealed class SuiviMiseAJour(Version actuelle)
{
    private const string Impossible = "Mise à jour impossible";
    private Version? _annoncee;

    public Version Actuelle => actuelle;
    public PhaseMiseAJour Phase { get; private set; }
    public VersionPubliee? Disponible { get; private set; }

    public ElementMenu Menu => Phase switch
    {
        PhaseMiseAJour.Recherche => new("Recherche d'une mise à jour…", false),
        PhaseMiseAJour.Telechargement => new($"Téléchargement de la {Disponible?.Version}…", false),
        _ when Disponible is { } d => new($"Installer la version {d.Version}", true),
        _ => new($"Rechercher une mise à jour ({actuelle})", true),
    };

    /// <summary>Faux si une recherche ou une installation est déjà en cours.</summary>
    public bool CommencerRecherche()
    {
        if (Phase != PhaseMiseAJour.Attente) return false;
        Phase = PhaseMiseAJour.Recherche;
        return true;
    }

    /// <summary>
    /// La bulle à montrer, ou null. Une recherche automatique qui échoue ne dérange pas ; une version
    /// trouvée seule s'annonce une fois ; une recherche demandée répond toujours.
    /// </summary>
    public Bulle? FinirRecherche(Verification resultat, bool manuelle)
    {
        Phase = PhaseMiseAJour.Attente;
        if (resultat.Disponible is not null) Disponible = resultat.Disponible;
        if (resultat.Erreur is { } erreur) return manuelle ? new Bulle(Impossible, erreur, true) : null;
        if (Disponible is { } d && (manuelle || d.Version != _annoncee))
        {
            _annoncee = d.Version;
            return new Bulle($"Vitrine {d.Version} disponible",
                $"Menu de l'icône > Installer la version {d.Version} : Vitrine se relance en quelques secondes.", false);
        }
        return manuelle ? new Bulle("Vitrine est à jour", $"Version {actuelle}", false) : null;
    }

    /// <summary>La version à installer, ou null s'il n'y en a pas ou si le suivi est occupé.</summary>
    public VersionPubliee? CommencerInstallation()
    {
        if (Phase != PhaseMiseAJour.Attente || Disponible is null) return null;
        Phase = PhaseMiseAJour.Telechargement;
        return Disponible;
    }

    /// <summary>L'installation a échoué : la version reste proposée.</summary>
    public Bulle EchecInstallation(string erreur)
    {
        Phase = PhaseMiseAJour.Attente;
        return new Bulle(Impossible, erreur, true);
    }
}
