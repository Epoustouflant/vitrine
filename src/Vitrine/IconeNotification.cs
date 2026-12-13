using System.Drawing;
using Forms = System.Windows.Forms;

namespace Vitrine;

/// <summary>
/// L'icône de la zone de notification : clic pour l'étagère, menu court (étagère, démarrage avec
/// Windows, mise à jour, quitter) et bulles.
/// </summary>
internal sealed class IconeNotification : IDisposable
{
    private readonly Forms.NotifyIcon _icone;

    public IconeNotification(App app, string titre)
    {
        var menu = new Forms.ContextMenuStrip();
        var etagere = new Forms.ToolStripMenuItem("Ouvrir l'étagère") { ShortcutKeyDisplayString = "Ctrl+Alt+V" };
        etagere.Font = new Font(etagere.Font, FontStyle.Bold);
        etagere.Click += (_, _) => app.OuvrirEtagere();
        menu.Items.Add(etagere);

        if (app.DemarrageDisponible)
        {
            var demarrage = new Forms.ToolStripMenuItem("Démarrer avec Windows") { CheckOnClick = true };
            menu.Opening += (_, _) => demarrage.Checked = app.DemarrerAvecWindows;
            demarrage.Click += (_, _) => app.ChoisirDemarrage(demarrage.Checked);
            menu.Items.Add(demarrage);
        }

        menu.Items.Add(app.CreerItemMiseAJour());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quitter", null, (_, _) => app.Quitter());

        _icone = new Forms.NotifyIcon
        {
            Icon = Logo(),
            Text = titre,
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icone.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) app.OuvrirEtagere();
        };
    }

    /// <summary>
    /// Le logo à la taille d'une petite icône (16 px à 100 %, 24 à 150 %…), pris dans le .ico
    /// embarqué, qui contient chaque taille : pas de réduction floue d'une grande image.
    /// </summary>
    private static Icon Logo()
    {
        using var flux = typeof(IconeNotification).Assembly.GetManifestResourceStream("Vitrine.logo.ico");
        return flux is null ? SystemIcons.Application : new Icon(flux, Forms.SystemInformation.SmallIconSize);
    }

    public void Bulle(Vitrine.Coeur.Bulle bulle) =>
        _icone.ShowBalloonTip(5000, bulle.Titre, bulle.Texte,
            bulle.Alerte ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        _icone.Visible = false;
        _icone.Dispose();
    }
}
