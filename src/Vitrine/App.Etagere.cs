using Vitrine.Coeur;
using Vitrine.Coeur.Placement;

namespace Vitrine;

// Zone de l'étagère (fil 2) : ce fichier lui appartient. Le socle n'appelle que ces deux méthodes.
public partial class App
{
    private static readonly Raccourci RaccourciEtagere = Raccourci.Lire("Ctrl+Alt+V");

    private Etagere? _etagere;

    /// <summary>Au lancement, après les réglages et avant les widgets.</summary>
    private void DemarrerEtagere()
    {
        _etagere = new Etagere(Widgets, new Placements(_magasin), _magasin, _journal, _raccourcis, Lancement.EstEssai);
        Services.Reglages = _etagere.OuvrirReglages;
        if (_raccourcis.Inscrire(RaccourciEtagere, _etagere.Basculer) is not null) return;
        _journal.Ecrire("étagère", $"raccourci {RaccourciEtagere} déjà pris par une autre app");
        // Une copie d'essai à côté d'une autre prend Ctrl+Alt+Maj+V.
        if (Lancement.EstEssai && _raccourcis.Inscrire(RaccourciEssai, _etagere.Basculer) is not null)
            _journal.Ecrire("étagère", $"copie d'essai : étagère sur {RaccourciEssai}");
    }

    private static readonly Raccourci RaccourciEssai = Raccourci.Lire("Ctrl+Alt+Maj+V");

    /// <summary>Clic sur l'icône, « Ouvrir l'étagère » (Ctrl+Alt+V l'ouvre ou la referme).</summary>
    internal void OuvrirEtagere() => _etagere?.Ouvrir();
}
