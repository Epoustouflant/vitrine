using System.Windows.Threading;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// La source « Bureau » : les fichiers du Bureau de l'utilisateur et du Bureau public, réunis.
/// Suivis par Windows (FileSystemWatcher), sans interrogation : un renommage est signalé tout de
/// suite (l'icône garde sa place), le reste est regroupé puis signalé une fois.
/// </summary>
internal sealed class SourceBureau : IDisposable
{
    private readonly List<FileSystemWatcher> _veilles = [];
    private readonly DispatcherTimer _regroupement;

    public SourceBureau(Dispatcher dispatcher)
    {
        _regroupement = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
        _regroupement.Tick += (_, _) =>
        {
            _regroupement.Stop();
            Change?.Invoke();
        };
        foreach (var dossier in Dossiers)
        {
            var veille = new FileSystemWatcher(dossier)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
                IncludeSubdirectories = false,
            };
            veille.Created += (_, _) => dispatcher.BeginInvoke(Regrouper);
            veille.Deleted += (_, _) => dispatcher.BeginInvoke(Regrouper);
            veille.Error += (_, _) => dispatcher.BeginInvoke(Regrouper);
            veille.Renamed += (_, e) => dispatcher.BeginInvoke(() =>
            {
                Renomme?.Invoke(e.OldFullPath, e.FullPath);
                Regrouper();
            });
            veille.EnableRaisingEvents = true;
            _veilles.Add(veille);
        }
    }

    /// <summary>Le Bureau de l'utilisateur et le Bureau public, ceux qui existent.</summary>
    public static IReadOnlyList<string> Dossiers =>
        new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }
            .Select(Environment.GetFolderPath)
            .Where(d => d.Length > 0 && Directory.Exists(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Des fichiers sont apparus ou partis (sur le fil de l'interface).</summary>
    public event Action? Change;

    /// <summary>Un fichier a été renommé : ancien chemin, nouveau (sur le fil de l'interface).</summary>
    public event Action<string, string>? Renomme;

    /// <summary>Les fichiers montrés par le Bureau (sans les fichiers cachés ni système, comme desktop.ini).</summary>
    public static IReadOnlyList<string> Lire()
    {
        var liste = new List<string>();
        foreach (var dossier in Dossiers)
        {
            try
            {
                liste.AddRange(new DirectoryInfo(dossier).EnumerateFileSystemInfos()
                    .Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
                    .Select(f => f.FullName));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Bureau illisible : ses icônes sortent des dossiers jusqu'au prochain changement.
            }
        }
        return liste;
    }

    private void Regrouper()
    {
        _regroupement.Stop();
        _regroupement.Start();
    }

    public void Dispose()
    {
        _regroupement.Stop();
        foreach (var veille in _veilles) veille.Dispose();
        _veilles.Clear();
    }
}
