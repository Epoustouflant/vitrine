using Microsoft.Win32;
using Vitrine.Coeur;

namespace Vitrine;

/// <summary>
/// La clé Run de l'utilisateur (<c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c>), où
/// Vitrine s'inscrivait avant la tâche planifiée : on n'y fait plus que retirer sa valeur.
/// </summary>
internal sealed class CleDemarrageRegistre : ICleDemarrage
{
    private const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public string? Lire(string nom)
    {
        using var cle = Registry.CurrentUser.OpenSubKey(Cle);
        return cle?.GetValue(nom) as string;
    }

    public void Supprimer(string nom)
    {
        using var cle = Registry.CurrentUser.OpenSubKey(Cle, writable: true);
        cle?.DeleteValue(nom, throwOnMissingValue: false);
    }
}
