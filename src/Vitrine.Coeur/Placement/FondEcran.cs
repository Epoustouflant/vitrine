namespace Vitrine.Coeur.Placement;

/// <summary>Disposition du fond d'écran (DESKTOP_WALLPAPER_POSITION de Windows, mêmes valeurs).</summary>
public enum PositionFond
{
    Centre = 0,
    Mosaique = 1,
    Etire = 2,
    Ajuste = 3,
    Rempli = 4,
    Etendu = 5,
}

/// <summary>
/// Où Windows pose l'image du fond d'écran, en pixels physiques : la plaque d'un widget floute
/// elle-même le morceau de fond qui est derrière elle (vrai flou gaussien, réglable).
/// </summary>
public static class FondEcran
{
    /// <summary>
    /// Le cadre de l'image à l'écran (il peut déborder de l'écran : rempli, centré). En mosaïque,
    /// le premier carreau, en haut à gauche de l'écran ; étendu, l'image couvre tout le bureau.
    /// </summary>
    public static Cadre Pose(PositionFond position, double largeurImage, double hauteurImage, Cadre ecran, Cadre bureau)
    {
        if (largeurImage <= 0 || hauteurImage <= 0) return ecran;
        switch (position)
        {
            case PositionFond.Etire:
                return ecran;
            case PositionFond.Mosaique:
                return new Cadre(ecran.X, ecran.Y, largeurImage, hauteurImage);
            case PositionFond.Centre:
                return Centrer(largeurImage, hauteurImage, ecran);
            case PositionFond.Ajuste:
                var a = Math.Min(ecran.Largeur / largeurImage, ecran.Hauteur / hauteurImage);
                return Centrer(largeurImage * a, hauteurImage * a, ecran);
            case PositionFond.Etendu:
                ecran = bureau;
                goto default;
            default: // Rempli
                var r = Math.Max(ecran.Largeur / largeurImage, ecran.Hauteur / hauteurImage);
                return Centrer(largeurImage * r, hauteurImage * r, ecran);
        }
    }

    private static Cadre Centrer(double largeur, double hauteur, Cadre ecran) =>
        new(ecran.X + (ecran.Largeur - largeur) / 2, ecran.Y + (ecran.Hauteur - hauteur) / 2, largeur, hauteur);
}
