using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Vitrine.Coeur.Modules;
using Vitrine.Coeur.Placement;
using Path = System.Windows.Shapes.Path;

namespace Vitrine;

/// <summary>
/// Le panneau de réglages d'un widget (maquette « reglages ») : ce que le widget déclare
/// (<see cref="IWidget.Reglages"/>), rangé par groupe. Tout s'applique aussitôt et se retient pour ce
/// widget seul ; rien à valider. Se ferme par ✕, Échap ou un clic ailleurs. Il prend le focus (pour
/// la frappe d'un texte), à la différence des widgets.
/// </summary>
internal sealed class PanneauReglages : FenetreSansFocus
{
    private const double OmbreWpf = 24; // marge laissée autour du verre pour son ombre, sans flou
    private const double Ecart = 12; // entre le widget et le panneau

    private readonly IEditeurReglages _editeur;
    private readonly Run _titre;
    private readonly StackPanel _lignes = new();
    private Action? _valider; // texte en cours de frappe, retenu avant de fermer ou de reconstruire
    private Ecran? _ecran;
    private Cadre? _pres;
    private (double X, double Y) _souris;
    private bool _ferme;
    private readonly Border _racine;
    private double Ombre => _racine.Margin.Left;

    /// <param name="supprimer">Action de gauche du pied (« Supprimer le dossier ») ; null pour aucune.</param>
    public PanneauReglages(IEditeurReglages editeur, (string Texte, Action Action)? supprimer = null)
    {
        _editeur = editeur;
        PrendLeFocus = true;
        Title = $"{editeur.Nom} : réglages";
        SizeToContent = SizeToContent.WidthAndHeight;
        UseLayoutRounding = true;
        FontFamily = Verre.Police;
        FontSize = 14;
        Foreground = Verre.Texte;

        var fermer = BoutonTexte("✕", "Fermer (Échap)", Fermer);
        fermer.Padding = new Thickness(6, 2, 6, 2);
        var entete = new DockPanel { Margin = new Thickness(2, 0, 0, 8) };
        DockPanel.SetDock(fermer, Dock.Right);
        entete.Children.Add(fermer);
        entete.Children.Add(new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Inlines =
            {
                (_titre = new Run(editeur.Nom) { FontSize = 15, FontWeight = FontWeights.Medium }),
                new Run("  Réglages") { FontSize = 13, FontWeight = FontWeights.Normal, Foreground = Verre.Doux },
            },
        });

        var defaut = BoutonTexte("Par défaut", editeur.AideParDefaut, () =>
        {
            _valider = null;
            _editeur.ToutParDefaut();
            Remplir();
        });
        defaut.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
        var boutons = new DockPanel();
        if (supprimer is { } s)
        {
            var gauche = BoutonTexte(s.Texte, s.Texte, () =>
            {
                Fermer();
                s.Action();
            });
            DockPanel.SetDock(gauche, Dock.Left);
            boutons.Children.Add(gauche);
        }
        boutons.Children.Add(defaut);
        var pied = new Border
        {
            BorderBrush = Verre.FiletLeger,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Margin = new Thickness(0, 10, 0, 0),
            Padding = new Thickness(0, 6, 0, 0),
            Child = boutons,
        };

        var racine = _racine = new Border
        {
            Margin = new Thickness(OmbreWpf),
            Width = 292,
            Padding = new Thickness(14, 10, 14, 8),
            CornerRadius = new CornerRadius(Verre.Rayon),
            Background = Verre.Menu,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            Effect = Verre.Ombre(30, 10, 0.45),
            Child = new StackPanel { Children = { entete, _lignes, pied } },
        };
        TextElement.SetFontFamily(racine, Verre.Police);
        TextElement.SetForeground(racine, Verre.Texte);
        Content = racine;

        Remplir();
        Deactivated += (_, _) => Fermer();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Fermer();
        };
        Closing += (_, _) =>
        {
            _ferme = true;
            Valider();
        };
        SizeChanged += (_, _) => Positionner();
    }

    /// <summary>
    /// Ferme le panneau, une seule fois : en se fermant il perd l'activation, et Windows le
    /// redemanderait (Close pendant la fermeture lève une exception).
    /// </summary>
    public void Fermer()
    {
        if (_ferme) return;
        _ferme = true;
        Close();
    }

    /// <summary>
    /// Montre le panneau à côté du widget posé (<paramref name="pres"/>, en pixels de l'écran), ou
    /// près de la souris pour un widget sans place.
    /// </summary>
    public void Montrer(Cadre? pres)
    {
        var ecrans = Ecrans.Lire();
        _souris = Natif.Curseur();
        _pres = pres;
        _ecran = pres is { } p ? Disposition.EcranDe(p, ecrans) : Ecrans.SousCurseur(ecrans);
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        Verre.Flouter(hwnd, _racine, 0.62); // teinte du panneau de la maquette
        // Posé d'abord sur son écran, pour en prendre l'échelle avant d'être mesuré.
        Natif.Placer(hwnd, new Cadre(_ecran.Travail.X, _ecran.Travail.Y, 1, 1), avecTaille: false);
        ToujoursDevant = true; // au-dessus du voile de l'étagère et d'un widget « toujours devant »
        Show();
        Positionner();
        Activate();
    }

    private void Positionner()
    {
        if (!IsVisible || _ecran is not { } ecran) return;
        var e = ecran.Echelle;
        var l = ActualWidth * e;
        var h = ActualHeight * e;
        var t = ecran.Travail;
        double x, y;
        if (_pres is { } p)
        {
            // À droite du widget s'il y a la place, sinon à sa gauche ; aligné sur son haut.
            x = p.Droite + (Ecart - Ombre) * e;
            if (x + l > t.Droite) x = p.X - (Ecart - Ombre) * e - l;
            y = p.Y - Ombre * e;
        }
        else
        {
            x = _souris.X - Ombre * e;
            y = _souris.Y - Ombre * e;
        }
        x = Math.Clamp(x, t.X - Ombre * e, Math.Max(t.X, t.Droite - l + Ombre * e));
        y = Math.Clamp(y, t.Y - Ombre * e, Math.Max(t.Y, t.Bas - h + Ombre * e));
        Natif.Placer(new WindowInteropHelper(this).Handle, new Cadre(x, y, l, h), avecTaille: false);
    }

    /// <summary>(Re)construit les lignes d'après les valeurs actuelles.</summary>
    private void Remplir()
    {
        Intituler();
        _lignes.Children.Clear();
        foreach (var groupe in _editeur.Reglages.GroupBy(r => r.Groupe))
        {
            _lignes.Children.Add(new TextBlock
            {
                Text = groupe.Key.ToUpperInvariant(),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Verre.Pale,
                Margin = new Thickness(2, _lignes.Children.Count == 0 ? 2 : 12, 0, 4),
            });
            foreach (var reglage in groupe) _lignes.Children.Add(Ligne(reglage));
        }
    }

    private FrameworkElement Ligne(Reglage reglage) => reglage switch
    {
        ReglageInterrupteur r => Rangee(r, Interrupteur(r)),
        ReglageChoix r => Rangee(r, Segments(r)),
        ReglageNombre r => Curseur(r),
        ReglageCouleur r => Nuancier(r),
        ReglageTexte r => Rangee(r, Champ(r)),
        ReglageSecret r => Rangee(r, ChampSecret(r)),
        _ => Rangee(reglage, new TextBlock { Text = "?", Foreground = Verre.Doux }),
    };

    /// <summary>Libellé à gauche, commande à droite.</summary>
    private static DockPanel Rangee(Reglage reglage, FrameworkElement commande)
    {
        var rangee = new DockPanel { MinHeight = 34, Margin = new Thickness(2, 0, 2, 0), ToolTip = reglage.Aide };
        commande.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(commande, Dock.Right);
        rangee.Children.Add(commande);
        rangee.Children.Add(new TextBlock
        {
            Text = reglage.Nom,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 10, 0),
        });
        return rangee;
    }

    private FrameworkElement Interrupteur(ReglageInterrupteur r)
    {
        var actif = _editeur.Valeur(r);
        var inter = MenuWidget.Interrupteur(actif);
        inter.Cursor = Cursors.Hand;
        inter.MouseLeftButtonUp += (_, _) => Changer(r, !actif);
        return inter;
    }

    private FrameworkElement Segments(ReglageChoix r)
    {
        var valeur = _editeur.Valeur(r);
        var boutons = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var option in r.Options)
        {
            var choisie = option.Valeur == valeur;
            var bouton = new Border
            {
                Padding = new Thickness(10, 4, 10, 4),
                CornerRadius = new CornerRadius(6),
                Background = choisie ? Verre.Choisi : Brushes.Transparent,
                Cursor = Cursors.Hand,
                Child = new TextBlock { Text = option.Nom, FontSize = 13, Foreground = choisie ? Verre.Texte : Verre.Doux },
            };
            Survol(bouton, choisie ? Verre.Choisi : Brushes.Transparent);
            bouton.MouseLeftButtonUp += (_, _) => Changer(r, option.Valeur);
            boutons.Children.Add(bouton);
        }
        return new Border
        {
            Padding = new Thickness(2),
            CornerRadius = new CornerRadius(8),
            Background = Verre.Survol,
            Child = boutons,
        };
    }

    /// <summary>Curseur : la valeur suit la souris (le widget aussi), et s'écrit au lâcher.</summary>
    private FrameworkElement Curseur(ReglageNombre r)
    {
        const double Largeur = 120;
        var valeur = _editeur.Valeur(r);
        var texte = new TextBlock { FontSize = 13, Foreground = Verre.Doux, MinWidth = 52, TextAlignment = TextAlignment.Right };
        var plein = new Border { Height = 2, CornerRadius = new CornerRadius(1), Background = Verre.Texte, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
        var bouton = new Ellipse
        {
            Width = 12,
            Height = 12,
            Fill = Brushes.White,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Effect = Verre.Ombre(3, 1, 0.4),
        };
        var piste = new Grid
        {
            Width = Largeur,
            Height = 18,
            Background = Brushes.Transparent, // toute la hauteur prend le clic
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, 8, 0),
            Children =
            {
                new Border { Height = 2, CornerRadius = new CornerRadius(1), Background = Verre.Filet },
                plein,
                bouton,
            },
        };
        void Montrer(double v)
        {
            var part = (v - r.Min) / (r.Max - r.Min);
            plein.Width = part * Largeur;
            bouton.Margin = new Thickness(part * (Largeur - 12), 0, 0, 0);
            texte.Text = r.Afficher(v);
        }
        void Suivre(MouseEventArgs e, bool enregistrer)
        {
            var part = Math.Clamp(e.GetPosition(piste).X / Largeur, 0, 1);
            var v = r.Corriger(r.Min + part * (r.Max - r.Min));
            _editeur.Changer(r, v, enregistrer);
            Montrer(v);
        }
        piste.MouseLeftButtonDown += (_, e) =>
        {
            piste.CaptureMouse();
            Suivre(e, enregistrer: false);
            e.Handled = true;
        };
        piste.MouseMove += (_, e) =>
        {
            if (piste.IsMouseCaptured) Suivre(e, enregistrer: false);
        };
        piste.MouseLeftButtonUp += (_, e) =>
        {
            if (!piste.IsMouseCaptured) return;
            piste.ReleaseMouseCapture();
            Suivre(e, enregistrer: true);
        };
        piste.LostMouseCapture += (_, _) => _editeur.Enregistrer();
        Montrer(valeur);

        var commande = new StackPanel { Orientation = Orientation.Horizontal, Children = { piste, texte } };
        return Rangee(r, commande);
    }

    private FrameworkElement Nuancier(ReglageCouleur r)
    {
        var valeur = _editeur.Valeur(r);
        var pastilles = new WrapPanel { Margin = new Thickness(0, 4, 0, 2) };
        foreach (var teinte in r.Nuancier)
        {
            var choisie = teinte == valeur;
            var rond = new Border
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(0, 0, 4, 4),
                CornerRadius = new CornerRadius(13),
                BorderThickness = new Thickness(2),
                BorderBrush = choisie ? Brushes.White : Brushes.Transparent,
                Padding = new Thickness(2),
                Cursor = Cursors.Hand,
                ToolTip = teinte,
                Child = new Ellipse
                {
                    Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(teinte)),
                    Stroke = Verre.Filet,
                    StrokeThickness = 1,
                },
            };
            rond.MouseLeftButtonUp += (_, _) => Changer(r, teinte);
            pastilles.Children.Add(rond);
        }
        // Nommée comme son groupe (« Couleur ») : le titre du groupe suffit ; sinon son nom au-dessus.
        if (r.Groupe == r.Nom) return new Border { Margin = new Thickness(2, 0, 2, 0), Child = pastilles, ToolTip = r.Aide };
        return new StackPanel
        {
            Margin = new Thickness(2, 4, 2, 0),
            ToolTip = r.Aide,
            Children = { new TextBlock { Text = r.Nom, Margin = new Thickness(0, 0, 0, 2) }, pastilles },
        };
    }

    private FrameworkElement Champ(ReglageTexte r)
    {
        var champ = new TextBox
        {
            Text = _editeur.Valeur(r),
            MaxLength = r.LongueurMax,
            FontSize = 13,
            Padding = new Thickness(3, 3, 3, 3),
            Background = Brushes.Transparent,
            Foreground = Verre.Texte,
            CaretBrush = Verre.Texte,
            SelectionBrush = Verre.Filet,
            BorderThickness = new Thickness(0),
        };
        champ.GotKeyboardFocus += (_, _) => _valider = () => _editeur.Changer(r, champ.Text);
        champ.LostKeyboardFocus += (_, _) => Valider();
        champ.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            Valider();
            Keyboard.Focus(this); // le panneau garde la frappe : Échap le ferme encore
        };
        // Coins arrondis comme la maquette : le cadre est porté par une bordure autour du champ.
        return new Border
        {
            Width = 140,
            CornerRadius = new CornerRadius(7),
            Background = Verre.Survol,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(2, 0, 2, 0),
            Child = champ,
        };
    }

    /// <summary>
    /// Champ masqué d'un secret : on colle, il est chiffré par Windows (<see cref="Secrets"/>) dès
    /// qu'on valide (Entrée ou focus perdu), puis le champ se vide. Laissé vide, il garde l'ancien.
    /// </summary>
    private FrameworkElement ChampSecret(ReglageSecret r)
    {
        var champ = new PasswordBox
        {
            FontSize = 13,
            Padding = new Thickness(3, 3, 3, 3),
            Background = Brushes.Transparent,
            Foreground = Verre.Texte,
            CaretBrush = Verre.Texte,
            SelectionBrush = Verre.Filet,
            BorderThickness = new Thickness(0),
        };
        var indice = new TextBlock
        {
            FontSize = 13,
            Margin = new Thickness(5, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Verre.Pale,
            IsHitTestVisible = false,
        };
        void Indiquer() => indice.Text = champ.Password != "" ? "" : _editeur.Valeur(r) == "" ? "À coller" : "Enregistré";
        Indiquer();
        champ.PasswordChanged += (_, _) => Indiquer();
        champ.GotKeyboardFocus += (_, _) => _valider = () =>
        {
            if (champ.Password.Trim() != "") _editeur.Changer(r, Secrets.Chiffrer(champ.Password));
            champ.Clear();
            Indiquer();
        };
        champ.LostKeyboardFocus += (_, _) => Valider();
        champ.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            Valider();
            Keyboard.Focus(this);
        };
        return new Border
        {
            Width = 140,
            CornerRadius = new CornerRadius(7),
            Background = Verre.Survol,
            BorderBrush = Verre.Filet,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(2, 0, 2, 0),
            ToolTip = "Chiffré par Windows pour ce compte ; coller un autre pour le remplacer",
            Child = new Grid { Children = { champ, indice } },
        };
    }

    private void Valider()
    {
        var valider = _valider;
        _valider = null;
        valider?.Invoke();
        if (valider is not null && !_ferme) Intituler();
    }

    /// <summary>Le nom peut être un des réglages (dossier renommé) : le titre le suit.</summary>
    private void Intituler()
    {
        _titre.Text = _editeur.Nom;
        Title = $"{_editeur.Nom} : réglages";
    }

    private void Changer<T>(Reglage<T> reglage, T valeur) where T : notnull
    {
        Valider();
        _editeur.Changer(reglage, valeur);
        if (!_ferme) Remplir();
    }

    private static Border BoutonTexte(string texte, string aide, Action action)
    {
        var bouton = new Border
        {
            Padding = new Thickness(8, 4, 8, 4),
            CornerRadius = new CornerRadius(6),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            ToolTip = aide,
            Child = new TextBlock { Text = texte, FontSize = 12, Foreground = Verre.Doux },
        };
        Survol(bouton, Brushes.Transparent);
        bouton.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            action();
        };
        return bouton;
    }

    private static void Survol(Border element, Brush repos)
    {
        element.MouseEnter += (_, _) => element.Background = Verre.Survol;
        element.MouseLeave += (_, _) => element.Background = repos;
    }
}
