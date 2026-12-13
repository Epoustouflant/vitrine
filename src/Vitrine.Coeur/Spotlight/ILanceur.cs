namespace Vitrine.Coeur.Spotlight;

/// <summary>Ce que Windows fait d'un résultat choisi. Sur le PC : l'Explorateur ; en test, simulé.</summary>
public interface ILanceur
{
    /// <summary>Ouvre un fichier, un dossier ou une appli (« shell:AppsFolder\… »).</summary>
    void Ouvrir(string cible);

    /// <summary>Ouvre le dossier qui contient l'élément, l'élément sélectionné.</summary>
    void Montrer(string chemin);

    /// <summary>Met le texte dans le presse-papiers.</summary>
    void Copier(string texte);
}
