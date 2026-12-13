namespace Vitrine.Coeur.Placement;

/// <summary>Les trois tailles d'un widget, choisies par son menu.</summary>
public enum Taille { Petit, Moyen, Grand }

/// <summary>Ce que le socle retient de la place d'un widget posé sur le bureau.</summary>
public sealed class PlacementWidget
{
    public Ancrage? Ancrage { get; set; }
    public Taille Taille { get; set; } = Taille.Moyen;
    public bool ToujoursDevant { get; set; }

    /// <summary>Facteur appliqué à la taille de base du widget (Moyen).</summary>
    public static double Facteur(Taille taille) => taille switch
    {
        Taille.Petit => 0.8,
        Taille.Grand => 1.25,
        _ => 1,
    };
}

/// <summary>
/// La place des widgets posés, retenue dans les réglages de chacun (<see cref="ReglagesWidget.Placement"/>).
/// Les tailles passées sont celles de base (cran Moyen), en pixels logiques.
/// </summary>
public sealed class Placements(MagasinReglages magasin)
{
    public PlacementWidget De(string id) => magasin.Widget(id).Placement ?? new PlacementWidget();

    /// <summary>Cadre du widget sur les écrans du moment, à sa taille choisie.</summary>
    public Cadre CadreDe(string id, double largeur, double hauteur, IReadOnlyList<Ecran> ecrans)
    {
        var p = De(id);
        var f = PlacementWidget.Facteur(p.Taille);
        return Disposition.Recaler(p.Ancrage, largeur * f, hauteur * f, ecrans);
    }

    /// <summary>Retient la place où le widget vient d'être lâché.</summary>
    public void Poser(string id, Cadre cadre, IReadOnlyList<Ecran> ecrans) =>
        Changer(id, p => p.Ancrage = Disposition.Ancrer(cadre, ecrans));

    /// <summary>Change la taille ; le widget garde son coin d'ancrage.</summary>
    public void ChoisirTaille(string id, Taille taille) => Changer(id, p => p.Taille = taille);

    public void ChoisirDevant(string id, bool devant) => Changer(id, p => p.ToujoursDevant = devant);

    private void Changer(string id, Action<PlacementWidget> modifier)
    {
        var r = magasin.Widget(id);
        r.Placement ??= new PlacementWidget();
        modifier(r.Placement);
        magasin.Enregistrer();
    }
}
