using Microsoft.Win32;
using Vitrine.Coeur;

namespace Vitrine;

/// <summary>La clé Run de l'utilisateur : <c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c>.</summary>
internal sealed class CleDemarrageRegistre : ICleDemarrage
{
    private const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public string? Lire(string nom)
    {
        using var cle = Registry.CurrentUser.OpenSubKey(Cle);
        return cle?.GetValue(nom) as string;
    }

    public void Ecrire(string nom, string commande)
    {
        using var cle = Registry.CurrentUser.CreateSubKey(Cle);
        cle.SetValue(nom, commande, RegistryValueKind.String);
    }

    public void Supprimer(string nom)
    {
        using var cle = Registry.CurrentUser.OpenSubKey(Cle, writable: true);
        cle?.DeleteValue(nom, throwOnMissingValue: false);
    }
}
