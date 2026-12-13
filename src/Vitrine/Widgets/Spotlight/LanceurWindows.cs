using System.Diagnostics;
using Vitrine.Coeur.Spotlight;

namespace Vitrine.Widgets.Spotlight;

/// <summary>Ouvre ce que l'utilisateur choisit, comme un double-clic dans l'Explorateur.</summary>
internal sealed class LanceurWindows : ILanceur
{
    public void Ouvrir(string cible)
    {
        if (cible.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{cible}\"") { UseShellExecute = true });
        else
            Process.Start(new ProcessStartInfo(cible) { UseShellExecute = true });
    }

    public void Montrer(string chemin) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{chemin}\"") { UseShellExecute = true });

    public void Copier(string texte) => System.Windows.Clipboard.SetText(texte);
}
