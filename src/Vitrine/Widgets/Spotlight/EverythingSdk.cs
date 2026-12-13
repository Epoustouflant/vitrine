using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Vitrine.Coeur.Spotlight;

namespace Vitrine.Widgets.Spotlight;

/// <summary>
/// Le client Everything 1.4 par son SDK (<c>Everything64.dll</c>, appelée par P/Invoke). L'état du
/// SDK est global au processus : une seule recherche à la fois, sous verrou. Chaque recherche
/// attend la réponse d'Everything (quelques ms) sur le fil de fond qui l'appelle.
/// </summary>
internal sealed partial class EverythingSdk : IEverything
{
    private const string Dll = "Everything64.dll";
    private const uint ErreurIpc = 2;
    private const uint DemandeNom = 0x1, DemandeDossier = 0x2, DemandeTaille = 0x10, DemandeDateModif = 0x40;
    private const uint TriDateModifDecroissante = 14;

    private static readonly Lock Verrou = new();

    public IReadOnlyList<EntreeEverything> Chercher(string recherche, int max)
    {
        lock (Verrou)
        {
            try
            {
                Everything_SetSearchW(recherche);
                Everything_SetRequestFlags(DemandeNom | DemandeDossier | DemandeTaille | DemandeDateModif);
                Everything_SetSort(TriDateModifDecroissante);
                Everything_SetMax((uint)max);
                if (!Everything_QueryW(true))
                {
                    var erreur = Everything_GetLastError();
                    throw erreur == ErreurIpc
                        ? new EverythingIndisponibleException(RaisonIndisponible.Ferme)
                        : new EverythingIndisponibleException(RaisonIndisponible.Erreur, $"erreur {erreur}");
                }
                var nombre = Everything_GetNumResults();
                var entrees = new List<EntreeEverything>((int)nombre);
                for (uint i = 0; i < nombre; i++)
                {
                    var nom = Marshal.PtrToStringUni(Everything_GetResultFileNameW(i)) ?? "";
                    var dossier = Marshal.PtrToStringUni(Everything_GetResultPathW(i)) ?? "";
                    var estDossier = Everything_IsFolderResult(i);
                    long? taille = !estDossier && Everything_GetResultSize(i, out var t) && t >= 0 ? t : null;
                    DateTime? modifie = Everything_GetResultDateModified(i, out var ft) && ft > 0 && ft != long.MaxValue
                        ? DateTime.FromFileTime(ft)
                        : null;
                    entrees.Add(new EntreeEverything(nom, dossier, estDossier, taille, modifie));
                }
                return entrees;
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                throw new EverythingIndisponibleException(RaisonIndisponible.BibliothequeAbsente, e.Message);
            }
        }
    }

    /// <summary>Lance le client en arrière-plan (« -startup » : dans la zone de notification, sans fenêtre).</summary>
    public void Lancer() => Process.Start(new ProcessStartInfo(CheminClient(), "-startup") { UseShellExecute = true });

    private static string CheminClient()
    {
        // L'installeur d'Everything inscrit son dossier ; sinon l'emplacement par défaut.
        foreach (var cle in new[] { @"SOFTWARE\voidtools\Everything", @"SOFTWARE\WOW6432Node\voidtools\Everything" })
        {
            if (Registry.LocalMachine.OpenSubKey(cle)?.GetValue("InstallLocation") is string dossier
                && File.Exists(Path.Combine(dossier, "Everything.exe")))
                return Path.Combine(dossier, "Everything.exe");
        }
        var programmes = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        return Path.Combine(programmes, "Everything", "Everything.exe");
    }

    [LibraryImport(Dll, StringMarshalling = StringMarshalling.Utf16)]
    private static partial void Everything_SetSearchW(string recherche);

    [LibraryImport(Dll)]
    private static partial void Everything_SetRequestFlags(uint drapeaux);

    [LibraryImport(Dll)]
    private static partial void Everything_SetSort(uint tri);

    [LibraryImport(Dll)]
    private static partial void Everything_SetMax(uint max);

    [LibraryImport(Dll)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Everything_QueryW([MarshalAs(UnmanagedType.Bool)] bool attendre);

    [LibraryImport(Dll)]
    private static partial uint Everything_GetLastError();

    [LibraryImport(Dll)]
    private static partial uint Everything_GetNumResults();

    [LibraryImport(Dll)]
    private static partial nint Everything_GetResultFileNameW(uint index);

    [LibraryImport(Dll)]
    private static partial nint Everything_GetResultPathW(uint index);

    [LibraryImport(Dll)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Everything_IsFolderResult(uint index);

    [LibraryImport(Dll)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Everything_GetResultSize(uint index, out long taille);

    [LibraryImport(Dll)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Everything_GetResultDateModified(uint index, out long dateFichier);
}
