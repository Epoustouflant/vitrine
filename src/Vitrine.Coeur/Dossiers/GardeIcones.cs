namespace Vitrine.Coeur.Dossiers;

/// <summary>Le réglage « Afficher les icônes du bureau » de l'Explorateur, retenu par Windows.</summary>
public interface IIconesBureau
{
    bool Visibles { get; }

    /// <summary>Montre ou masque les icônes. Faux si l'Explorateur n'a pas répondu.</summary>
    bool Montrer(bool visibles);
}

/// <summary>
/// Les icônes de Windows, masquées tant que les dossiers les montrent. Le masquage reste posé
/// entre deux sessions (le bureau démarre sur le fond seul, sans le saut des icônes qui
/// disparaissent) ; Vitrine retient dans ses réglages que c'est elle qui l'a posé, pour ne remettre
/// que ce qu'elle a masqué. Les icônes reviennent : quand on quitte Vitrine par son menu, quand on
/// coupe les dossiers, à la désinstallation (<c>--remettre-icones</c>), et au lancement si les
/// dossiers n'ont pas pu s'afficher (après un plantage).
/// </summary>
public sealed class GardeIcones(IIconesBureau icones, MagasinReglages magasin)
{
    private bool Marque
    {
        get => magasin.Actuels.IconesMasqueesParVitrine;
        set
        {
            if (magasin.Actuels.IconesMasqueesParVitrine == value) return;
            magasin.Actuels.IconesMasqueesParVitrine = value;
            magasin.Enregistrer();
        }
    }

    /// <summary>Les dossiers sont affichés : on masque les icônes, si Léo ne l'a pas déjà fait lui-même.</summary>
    public void Masquer()
    {
        if (!icones.Visibles) return; // déjà masquées : par nous la dernière fois, ou par Léo
        if (icones.Montrer(false)) Marque = true;
    }

    /// <summary>Remet les icônes que Vitrine a masquées (départ voulu, dossiers coupés, désinstallation).</summary>
    public void Remettre()
    {
        if (!Marque) return;
        if (icones.Visibles || icones.Montrer(true)) Marque = false;
    }

    /// <summary>Une fois les widgets lancés : sans dossiers à l'écran, les icônes reviennent.</summary>
    public void AuLancement(bool dossiersAllumes)
    {
        if (!dossiersAllumes) Remettre();
    }
}
