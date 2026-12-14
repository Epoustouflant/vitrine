namespace Vitrine.Coeur.Placement;

public static partial class Disposition
{
    /// <summary>Pas de la grille des dossiers, en pixels logiques (maquette du bureau).</summary>
    public const double Pas = 15;

    /// <summary>Dossiers par ligne quand ils sont placés d'office.</summary>
    private const int ParLigne = 4;

    /// <summary>
    /// Cadre d'un dossier glissé à cette position : il saute au cran de la grille le plus proche,
    /// comptée depuis le coin haut gauche de la zone de travail de son écran, et reste entier dans
    /// cette zone. Sans aimant (Maj), il reste où on le lâche.
    /// </summary>
    public static Cadre Grille(Cadre propose, Ecran ecran, bool actif)
    {
        var travail = ecran.Travail;
        if (actif)
        {
            var pas = Pas * ecran.Echelle;
            propose = propose with
            {
                X = travail.X + Math.Round((propose.X - travail.X) / pas) * pas,
                Y = travail.Y + Math.Round((propose.Y - travail.Y) / pas) * pas,
            };
        }
        return Contenir(propose, travail);
    }

    /// <summary>
    /// Place d'office du dossier de rang <paramref name="rang"/> (0 pour le premier) : en lignes de
    /// quatre, en haut à gauche de l'écran principal, sur la grille.
    /// </summary>
    public static Ancrage PlaceEnGrille(int rang) => new()
    {
        Coin = Coin.HautGauche,
        EcartX = Pas + rang % ParLigne * 12 * Pas,
        EcartY = Pas + rang / ParLigne * 10 * Pas,
    };
}
