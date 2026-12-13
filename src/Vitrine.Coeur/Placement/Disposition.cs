namespace Vitrine.Coeur.Placement;

/// <summary>
/// Calculs du placement des widgets sur le bureau, sans WPF : ancrage déduit de la position,
/// recalage quand les écrans changent, aimant pendant le glisser. Cadres en pixels physiques ;
/// écarts retenus en pixels logiques (DIP), pour survivre à un changement d'échelle.
/// </summary>
public static partial class Disposition
{
    /// <summary>
    /// Ancrage d'un widget posé à ce cadre : l'écran qui en porte la plus grande part, le coin de
    /// sa zone de travail le plus proche du centre du widget, et l'écart à ce coin.
    /// </summary>
    public static Ancrage Ancrer(Cadre widget, IReadOnlyList<Ecran> ecrans)
    {
        var ecran = EcranDe(widget, ecrans);
        var travail = ecran.Travail;
        var aDroite = widget.CentreX > travail.CentreX;
        var enBas = widget.CentreY > travail.CentreY;
        var coin = (aDroite, enBas) switch
        {
            (false, false) => Coin.HautGauche,
            (true, false) => Coin.HautDroite,
            (false, true) => Coin.BasGauche,
            (true, true) => Coin.BasDroite,
        };
        var ecartX = aDroite ? travail.Droite - widget.Droite : widget.X - travail.X;
        var ecartY = enBas ? travail.Bas - widget.Bas : widget.Y - travail.Y;
        return new Ancrage
        {
            Ecran = ecran.Nom,
            ZoneEcran = ecran.Zone,
            Coin = coin,
            EcartX = ecartX / ecran.Echelle,
            EcartY = ecartY / ecran.Echelle,
        };
    }

    /// <summary>Marge entre un widget et le bord de l'écran ou son voisin, en pixels logiques.</summary>
    public const double Marge = 24;

    /// <summary>
    /// Cadre d'un widget (taille en pixels logiques) d'après son ancrage et les écrans du moment.
    /// L'écran disparu est remplacé par le principal, au même coin : l'ancrage, lui, ne change pas,
    /// et le widget revient quand l'écran revient. Le widget reste toujours entier dans la zone de
    /// travail. Sans ancrage : en haut à droite de l'écran principal.
    /// </summary>
    public static Cadre Recaler(Ancrage? ancrage, double largeur, double hauteur, IReadOnlyList<Ecran> ecrans)
    {
        ancrage ??= new Ancrage { Coin = Coin.HautDroite, EcartX = Marge, EcartY = Marge };
        var ecran = EcranPour(ancrage, ecrans);
        var travail = ecran.Travail;
        var l = largeur * ecran.Echelle;
        var h = hauteur * ecran.Echelle;
        var ecartX = ancrage.EcartX * ecran.Echelle;
        var ecartY = ancrage.EcartY * ecran.Echelle;
        var x = ancrage.Coin is Coin.HautDroite or Coin.BasDroite ? travail.Droite - ecartX - l : travail.X + ecartX;
        var y = ancrage.Coin is Coin.BasGauche or Coin.BasDroite ? travail.Bas - ecartY - h : travail.Y + ecartY;
        return Contenir(new Cadre(x, y, l, h), travail);
    }

    /// <summary>
    /// L'écran d'un ancrage : le même nom et la même zone, sinon la même zone (Windows l'a
    /// renuméroté), sinon le même nom (sa définition a changé), sinon le principal.
    /// </summary>
    public static Ecran EcranPour(Ancrage ancrage, IReadOnlyList<Ecran> ecrans)
    {
        if (ecrans.Count == 0) throw new ArgumentException("Aucun écran", nameof(ecrans));
        return ecrans.FirstOrDefault(e => e.Nom == ancrage.Ecran && e.Zone == ancrage.ZoneEcran)
               ?? ecrans.FirstOrDefault(e => e.Zone == ancrage.ZoneEcran)
               ?? ecrans.FirstOrDefault(e => e.Nom == ancrage.Ecran)
               ?? ecrans.FirstOrDefault(e => e.Principal)
               ?? ecrans[0];
    }

    /// <summary>Déplace le cadre pour qu'il tienne dans la zone (collé en haut à gauche s'il est trop grand).</summary>
    public static Cadre Contenir(Cadre cadre, Cadre zone) => cadre with
    {
        X = Math.Max(zone.X, Math.Min(cadre.X, zone.Droite - cadre.Largeur)),
        Y = Math.Max(zone.Y, Math.Min(cadre.Y, zone.Bas - cadre.Hauteur)),
    };

    /// <summary>L'écran qui porte la plus grande part du cadre ; à défaut le plus proche.</summary>
    public static Ecran EcranDe(Cadre cadre, IReadOnlyList<Ecran> ecrans)
    {
        if (ecrans.Count == 0) throw new ArgumentException("Aucun écran", nameof(ecrans));
        var meilleur = ecrans.MaxBy(e => e.Zone.Recouvrement(cadre))!;
        if (meilleur.Zone.Recouvrement(cadre) > 0) return meilleur;
        return ecrans.MinBy(e => Distance(e.Zone, cadre.CentreX, cadre.CentreY))!;
    }

    private static double Distance(Cadre zone, double x, double y)
    {
        var dx = Math.Max(0, Math.Max(zone.X - x, x - zone.Droite));
        var dy = Math.Max(0, Math.Max(zone.Y - y, y - zone.Bas));
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
