using System.Runtime.InteropServices;

namespace Vitrine;

/// <summary>Heure d'ouverture de la session Windows en cours, pour mesurer le démarrage.</summary>
internal static partial class SessionWindows
{
    private const int WTSSessionInfo = 24;
    private const int WTS_CURRENT_SESSION = -1;

    // WTSINFOW : 8 DWORD (32 octets), puis WinStationName[32], Domain[17] et UserName[21] en
    // caractères de 2 octets (140 octets, jusqu'à 172), alignés sur 8 (176) ; viennent ensuite
    // ConnectTime, DisconnectTime, LastInputTime, puis LogonTime, des FILETIME.
    private const int DecalageLogonTime = 176 + 3 * 8;

    [LibraryImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSQuerySessionInformation(nint serveur, int session, int classe, out nint tampon, out int octets);

    [LibraryImport("wtsapi32.dll")]
    private static partial void WTSFreeMemory(nint memoire);

    /// <summary>L'heure d'ouverture de session ; null si Windows ne la donne pas.</summary>
    public static DateTimeOffset? Ouverture()
    {
        if (!WTSQuerySessionInformation(0, WTS_CURRENT_SESSION, WTSSessionInfo, out var tampon, out var octets))
            return null;
        try
        {
            if (octets < DecalageLogonTime + 8) return null;
            var temps = Marshal.ReadInt64(tampon, DecalageLogonTime);
            if (temps <= 0) return null;
            var heure = DateTimeOffset.FromFileTime(temps);
            return heure <= DateTimeOffset.Now ? heure : null;
        }
        finally
        {
            WTSFreeMemory(tampon);
        }
    }
}
