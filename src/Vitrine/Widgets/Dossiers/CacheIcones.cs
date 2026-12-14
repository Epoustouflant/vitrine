using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vitrine.Coeur.Dossiers;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// Nom affiché et icône de chaque fichier du Bureau, demandés à l'Explorateur sur des fils de fond
/// (STA, quatre au plus, le temps d'un lot : ~25 ms par icône), gardés en mémoire tant que les dossiers sont allumés. Lu et rempli sur
/// le fil de l'interface.
/// </summary>
internal sealed class CacheIcones(int taille)
{
    private readonly Dictionary<string, (string? Nom, ImageSource? Icone)> _fiches = new(StringComparer.OrdinalIgnoreCase);

    public string Nom(string chemin) =>
        _fiches.TryGetValue(chemin, out var f) && !string.IsNullOrEmpty(f.Nom) ? f.Nom : Rangement.NomAffiche(chemin);

    public ImageSource? Icone(string chemin) => _fiches.TryGetValue(chemin, out var f) ? f.Icone : null;

    public void Oublier(string chemin) => _fiches.Remove(chemin);

    /// <summary>Charge ce qui manque ; à attendre sur le fil de l'interface.</summary>
    public async Task Charger(IEnumerable<string> chemins)
    {
        var manquants = chemins.Where(c => !_fiches.ContainsKey(c)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (manquants.Count == 0) return;
        var fils = Math.Clamp(manquants.Count / 8, 1, 4);
        var lots = manquants.Select((c, i) => (c, i)).GroupBy(x => x.i % fils, x => x.c).Select(g => SurFilSta(g.ToList(), taille));
        foreach (var lot in await Task.WhenAll(lots))
            foreach (var (chemin, nom, icone) in lot)
                _fiches[chemin] = (nom, icone);
    }

    private static Task<List<(string, string?, BitmapSource?)>> SurFilSta(List<string> chemins, int taille)
    {
        var fin = new TaskCompletionSource<List<(string, string?, BitmapSource?)>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var fil = new Thread(() =>
        {
            var lus = new List<(string, string?, BitmapSource?)>();
            foreach (var chemin in chemins)
            {
                try
                {
                    var (nom, icone) = Shell.Lire(chemin, taille);
                    lus.Add((chemin, nom, icone));
                }
                catch (Exception)
                {
                    lus.Add((chemin, null, null)); // fichier parti entre-temps, raccourci cassé : nom seul
                }
            }
            fin.SetResult(lus);
        })
        {
            IsBackground = true,
            Name = "Icônes du bureau",
        };
        fil.SetApartmentState(ApartmentState.STA);
        fil.Start();
        return fin.Task;
    }
}
