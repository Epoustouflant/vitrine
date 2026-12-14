using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vitrine.Coeur.Maison;
using Vitrine.Coeur.Modules;

namespace Vitrine.Widgets.Maison;

/// <summary>
/// Base des widgets Maison (Chambre, Lumières) : ils partagent une seule connexion WebSocket à Home
/// Assistant (<see cref="PartageMaison"/>), qui pousse les changements ; rien n'est interrogé.
/// L'adresse et le jeton sont des réglages communs aux deux widgets (section « maison »), le jeton
/// chiffré par Windows. Une connexion en défaut grise le contenu et dit quoi faire.
/// </summary>
public abstract class WidgetMaison : WidgetPose
{
    private const string GroupeHa = "Home Assistant";

    protected static readonly ReglageTexte Adresse = new("ha.adresse", "Adresse", GroupeHa, AdresseHomeAssistant.ParDefaut, 120)
    {
        Partage = "maison",
        Aide = "Adresse de Home Assistant, commune aux widgets Maison",
    };

    protected static readonly ReglageSecret Jeton = new("ha.jeton", "Jeton", GroupeHa)
    {
        Partage = "maison",
        Aide = "Jeton longue durée : Home Assistant › profil › Sécurité › Créer un jeton",
    };

    private static PartageMaison? _partage;
    private static Action<string>? _journal;

    /// <summary>Une connexion pour toute l'app ; elle écrit au journal du dernier widget qui l'a prise.</summary>
    private static PartageMaison Partage => _partage ??= new((adresse, jeton) =>
    {
        var connexion = new ConnexionHomeAssistant(adresse, jeton, CanalWebSocket.Ouvrir);
        connexion.Note += note => _journal?.Invoke($"Home Assistant : {note}");
        return connexion;
    });

    private ContexteWidget? _contexte;
    private PartageMaison.Abonne? _abonne;
    private bool _redessinAttendu;
    private TextBlock? _message;
    private FrameworkElement? _corps;

    /// <summary>Ses réglages propres, avant l'adresse et le jeton.</summary>
    protected abstract IReadOnlyList<Reglage> ReglagesPropres { get; }

    public sealed override IReadOnlyList<Reglage> Reglages => [.. ReglagesPropres, Adresse, Jeton];

    /// <summary>Les entités que le widget montre, d'après ses réglages.</summary>
    protected abstract IReadOnlyCollection<string> Entites(ContexteWidget contexte);

    /// <summary>Construit le contenu vivant (appelé à l'allumage et quand un réglage change).</summary>
    protected abstract FrameworkElement Construire(ContexteWidget contexte);

    /// <summary>Remet le contenu à jour d'après les états (sur le fil de l'interface, léger).</summary>
    protected abstract void Actualiser(ContexteWidget contexte);

    /// <summary>La connexion du widget allumé, pour lire un état ou appeler un service.</summary>
    protected PartageMaison.Abonne? Maison => _abonne;

    protected sealed override FrameworkElement CreerContenu(ContexteWidget contexte)
    {
        _contexte = contexte;
        var cadre = new Grid();
        _message = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            FontSize = 13.5,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0),
            Foreground = new SolidColorBrush(Color.FromRgb(0xD6, 0xB0, 0x6E)),
            Visibility = Visibility.Collapsed,
        };
        void Reconstruire()
        {
            cadre.Children.Clear();
            cadre.Children.Add(_corps = Construire(contexte));
            cadre.Children.Add(_message);
            Redessiner();
        }
        Brancher();
        Reconstruire();
        contexte.ReglageChange += r =>
        {
            if (r == Adresse || r == Jeton || EstUneEntite(r)) Brancher();
            Reconstruire();
        };
        contexte.AlExtinction(() =>
        {
            _abonne?.Dispose();
            _abonne = null;
            _contexte = null;
        });
        return cadre;
    }

    /// <summary>Vrai pour un réglage qui nomme une entité suivie : la connexion doit la suivre.</summary>
    protected virtual bool EstUneEntite(Reglage reglage) => false;

    /// <summary>(Re)prend la connexion partagée avec l'adresse, le jeton et les entités du moment.</summary>
    private void Brancher()
    {
        if (_contexte is not { } contexte) return;
        var ancien = _abonne;
        _journal = contexte.Journaliser;
        _abonne = Partage.Prendre(contexte.Valeur(Adresse), Secrets.Dechiffrer(contexte.Valeur(Jeton)), Entites(contexte), Demander);
        // Rendue après : une connexion qui sert encore ne se ferme pas entre les deux.
        ancien?.Dispose();
    }

    /// <summary>Un changement arrive d'un fil de fond : un seul redessin en attente à la fois.</summary>
    private void Demander()
    {
        if (_contexte is not { } contexte) return;
        lock (this)
        {
            if (_redessinAttendu) return;
            _redessinAttendu = true;
        }
        contexte.SurInterface(() =>
        {
            lock (this) _redessinAttendu = false;
            Redessiner();
        });
    }

    private void Redessiner()
    {
        if (_contexte is not { } contexte || _message is null || _corps is null) return;
        var texte = _abonne is null ? null : TextesMaison.Connexion(_abonne.Etat, _abonne.ProchainEssai);
        _message.Text = texte ?? "";
        _message.Visibility = texte is null ? Visibility.Collapsed : Visibility.Visible;
        _corps.Opacity = texte is null ? 1 : 0.15;
        _corps.IsHitTestVisible = texte is null;
        Actualiser(contexte);
    }

    /// <summary>Vrai quand le widget se place (étagère ouverte) : un clic sert alors à le glisser, pas à agir.</summary>
    protected static bool EnPlacement(DependencyObject element) =>
        Window.GetWindow(element) is FenetreWidget { Etagere.Ouverte: true };

    /// <summary>Titre en haut du widget, avec un texte à droite (« CO₂ 820 »).</summary>
    protected static (DockPanel Ligne, TextBlock Droite) Entete(string titre)
    {
        var ligne = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var droite = new TextBlock { FontSize = 13, Foreground = Verre.Doux, VerticalAlignment = VerticalAlignment.Bottom };
        DockPanel.SetDock(droite, Dock.Right);
        ligne.Children.Add(droite);
        ligne.Children.Add(new TextBlock
        {
            Text = titre,
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            Foreground = Verre.Doux,
            VerticalAlignment = VerticalAlignment.Bottom,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        return (ligne, droite);
    }
}
