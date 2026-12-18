using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Vitrine.Coeur.Dossiers;

namespace Vitrine.Widgets.Dossiers;

/// <summary>
/// La source « Bureau » : les fichiers du Bureau de l'utilisateur et du Bureau public, réunis.
/// Suivis par Windows (FileSystemWatcher), sans interrogation : un renommage est signalé tout de
/// suite (l'icône garde sa place), le reste est regroupé puis signalé une fois. S'y ajoutent les
/// icônes système que Windows montre sur le Bureau (la Corbeille d'abord) ; celle de la Corbeille
/// change quand on la vide ou la remplit, signalé par l'Explorateur (SHChangeNotifyRegister).
/// </summary>
internal sealed partial class SourceBureau : IDisposable
{
    public const string Corbeille = "::{645FF040-5081-101B-9F08-00AA002F954E}";
    private const int MessageCorbeille = 0x0400 + 0x56; // WM_USER + 0x56

    private readonly List<FileSystemWatcher> _veilles = [];
    private readonly DispatcherTimer _regroupement;
    private readonly DispatcherTimer _corbeille;
    private HwndSource? _fenetre;
    private uint _abonnement;

    public SourceBureau(Dispatcher dispatcher)
    {
        _regroupement = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
        _regroupement.Tick += (_, _) =>
        {
            _regroupement.Stop();
            Change?.Invoke();
        };
        _corbeille = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
        _corbeille.Tick += (_, _) =>
        {
            _corbeille.Stop();
            CorbeilleChange?.Invoke();
        };
        SuivreCorbeille();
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

    /// <summary>La Corbeille a été vidée ou remplie : son icône est à relire (sur le fil de l'interface).</summary>
    public event Action? CorbeilleChange;

    /// <summary>
    /// Les icônes montrées par le Bureau : icônes système d'abord, puis les fichiers (sans les
    /// fichiers cachés ni système, comme desktop.ini).
    /// </summary>
    public static IReadOnlyList<string> Lire()
    {
        var liste = new List<string>(IconesSysteme.Montrees(Masquage));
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

    /// <summary>Le réglage « Icônes du bureau » de Windows pour ce CLSID (null : jamais touché).</summary>
    private static int? Masquage(string clsid)
    {
        try
        {
            using var cle = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel");
            return cle?.GetValue(clsid) is int v ? v : null;
        }
        catch (Exception e) when (e is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Fenêtre de messages seule (jamais montrée) qui reçoit de l'Explorateur les changements de la
    /// Corbeille, de ses dossiers sur chaque disque compris.
    /// </summary>
    private void SuivreCorbeille()
    {
        if (SHParseDisplayName(Corbeille, 0, out var pidl, 0, out _) != 0 || pidl == 0) return;
        try
        {
            _fenetre = new HwndSource(new HwndSourceParameters("Vitrine corbeille") { ParentWindow = new nint(-3) /* HWND_MESSAGE */ });
            _fenetre.AddHook((nint _, int message, nint _, nint _, ref bool traite) =>
            {
                if (message != MessageCorbeille) return 0;
                traite = true;
                _corbeille.Stop();
                _corbeille.Start();
                return 0;
            });
            var entree = new Entree { Pidl = pidl, Recursif = 1 };
            _abonnement = SHChangeNotifyRegister(_fenetre.Handle, 0x0001 | 0x0002 /* interruption, shell */,
                0x7FFFFFFF /* SHCNE_ALLEVENTS */, MessageCorbeille, 1, ref entree);
        }
        finally
        {
            Marshal.FreeCoTaskMem(pidl);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Entree
    {
        public nint Pidl;
        public int Recursif;
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHParseDisplayName(string nom, nint contexte, out nint pidl, uint demandes, out uint obtenus);

    [LibraryImport("shell32.dll")]
    private static partial uint SHChangeNotifyRegister(nint fenetre, int sources, int evenements, int message, int nombre, ref Entree entrees);

    [LibraryImport("shell32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SHChangeNotifyDeregister(uint abonnement);

    private void Regrouper()
    {
        _regroupement.Stop();
        _regroupement.Start();
    }

    public void Dispose()
    {
        _regroupement.Stop();
        _corbeille.Stop();
        if (_abonnement != 0) SHChangeNotifyDeregister(_abonnement);
        _abonnement = 0;
        _fenetre?.Dispose();
        _fenetre = null;
        foreach (var veille in _veilles) veille.Dispose();
        _veilles.Clear();
    }
}
