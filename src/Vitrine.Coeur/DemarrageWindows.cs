namespace Vitrine.Coeur;

/// <summary>La valeur de lancement dans <c>HKCU\…\CurrentVersion\Run</c> (implémentée dans l'app).</summary>
public interface ICleDemarrage
{
    string? Lire(string nom);
    void Ecrire(string nom, string commande);
    void Supprimer(string nom);
}

/// <summary>
/// Démarrage avec Windows : une valeur « Vitrine » dans la clé Run de l'utilisateur, qui suit le
/// réglage <see cref="ReglagesVitrine.DemarrerAvecWindows"/> et le chemin actuel de l'exe (un exe
/// déplacé est réinscrit au lancement suivant).
/// </summary>
public sealed class DemarrageWindows(ICleDemarrage cle, string cheminExe, string nom = Lancement.Nom)
{
    public string Commande => $"\"{cheminExe}\"";

    public bool EstInscrit => cle.Lire(nom) is not null;

    public void Appliquer(bool voulu)
    {
        var actuelle = cle.Lire(nom);
        if (voulu && !string.Equals(actuelle, Commande, StringComparison.OrdinalIgnoreCase))
            cle.Ecrire(nom, Commande);
        else if (!voulu && actuelle is not null)
            cle.Supprimer(nom);
    }
}
