using Vitrine.Coeur;

namespace Vitrine;

// Zone de l'étagère (fil 2) : ce fichier lui appartient. Le socle n'appelle que ces deux méthodes.
public partial class App
{
    private static readonly Raccourci RaccourciEtagere = Raccourci.Lire("Ctrl+Alt+V");

    /// <summary>Au lancement, après les réglages et avant les widgets.</summary>
    private void DemarrerEtagere()
    {
        if (_raccourcis.Inscrire(RaccourciEtagere, OuvrirEtagere) is null)
            _journal.Ecrire("étagère", $"raccourci {RaccourciEtagere} déjà pris par une autre app");
    }

    /// <summary>Clic sur l'icône, « Ouvrir l'étagère » ou Ctrl+Alt+V.</summary>
    internal void OuvrirEtagere() => _journal.Ecrire("étagère", "pas encore là (fil 2)");
}
