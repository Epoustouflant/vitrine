namespace Vitrine.Coeur;

/// <summary>
/// Journal texte de Vitrine (<see cref="Chemins.Journal"/>) : une ligne par événement notable,
/// jamais en boucle. Au-delà de <c>tailleMax</c>, l'ancien devient <c>.1</c> (un seul gardé).
/// Une écriture impossible est ignorée : le journal ne fait jamais tomber l'app.
/// </summary>
public sealed class Journal(string chemin, long tailleMax = 1_000_000, Func<DateTimeOffset>? horloge = null)
{
    private readonly Lock _verrou = new();
    private readonly Func<DateTimeOffset> _horloge = horloge ?? (() => DateTimeOffset.Now);

    public string Chemin => chemin;

    public void Ecrire(string source, string texte)
    {
        var ligne = $"{_horloge():yyyy-MM-dd HH:mm:ss} [{source}] {texte}{Environment.NewLine}";
        lock (_verrou)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
                var info = new FileInfo(chemin);
                if (info.Exists && info.Length > tailleMax)
                    File.Move(chemin, chemin + ".1", overwrite: true);
                File.AppendAllText(chemin, ligne);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    public void Erreur(string source, string quoi, Exception e) =>
        Ecrire(source, $"{quoi} : {e.GetType().Name} : {e.Message}");
}
