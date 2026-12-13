namespace Vitrine.Coeur.Placement;

/// <summary>Un segment à dessiner, en pixels physiques.</summary>
public readonly record struct Trait(double X1, double Y1, double X2, double Y2);

/// <summary>Une cote : le segment mesuré et sa longueur affichée, en pixels logiques.</summary>
public readonly record struct Cote(Trait Trait, double Valeur);

/// <summary>Le cadre retenu pendant le glisser, avec les guides et cotes de l'aimant qui l'a pris.</summary>
public sealed record Aimantage(Cadre Cadre, IReadOnlyList<Trait> Guides, IReadOnlyList<Cote> Cotes);

public static partial class Disposition
{
    /// <summary>
    /// Cadre d'un widget glissé à cette position sur cet écran. Il reste entier dans la zone de
    /// travail. Aimant actif, chaque axe saute, s'il en est à moins d'une marge, sur le plus proche
    /// de : la marge au bord de l'écran, le milieu de l'écran, le bord ou l'axe aligné d'un voisin, la marge à un voisin qu'il
    /// longe. Sans aimant (Maj), il reste où on le lâche.
    /// </summary>
    public static Aimantage Aimanter(Cadre propose, Ecran ecran, IReadOnlyList<Cadre> voisins, bool actif)
    {
        var travail = ecran.Travail;
        var cadre = Contenir(propose, travail);
        if (!actif) return new Aimantage(cadre, [], []);

        var marge = Marge * ecran.Echelle;
        var proches = voisins.Where(v => v.Recouvrement(travail) > 0).ToList();
        var x = Choisir(cadre.X, marge, CandidatsX(cadre, travail, proches, marge), travail.X, travail.Droite - cadre.Largeur);
        var y = Choisir(cadre.Y, marge, CandidatsY(cadre, travail, proches, marge), travail.Y, travail.Bas - cadre.Hauteur);
        cadre = cadre with { X = x?.Valeur ?? cadre.X, Y = y?.Valeur ?? cadre.Y };

        var guides = new List<Trait>();
        var cotes = new List<Cote>();
        foreach (var c in new[] { x, y })
        {
            if (c is null) continue;
            if (c.Guide?.Invoke(cadre) is { } g) guides.Add(g);
            if (c.Cote?.Invoke(cadre) is { } t) cotes.Add(new Cote(t, Marge));
        }
        return new Aimantage(cadre, guides, cotes);
    }

    private sealed record Candidat(double Valeur, Func<Cadre, Trait>? Guide = null, Func<Cadre, Trait>? Cote = null);

    private static Candidat? Choisir(double actuel, double portee, IEnumerable<Candidat> candidats, double min, double max) =>
        candidats
            .Where(c => c.Valeur >= min - 0.5 && c.Valeur <= max + 0.5 && Math.Abs(c.Valeur - actuel) <= portee)
            .MinBy(c => Math.Abs(c.Valeur - actuel));

    private static IEnumerable<Candidat> CandidatsX(Cadre w, Cadre t, List<Cadre> voisins, double m)
    {
        yield return new Candidat(t.X + m,
            c => new Trait(c.X, t.Y, c.X, t.Bas),
            c => new Trait(t.X, c.CentreY, c.X, c.CentreY));
        yield return new Candidat(t.Droite - m - w.Largeur,
            c => new Trait(c.Droite, t.Y, c.Droite, t.Bas),
            c => new Trait(c.Droite, c.CentreY, t.Droite, c.CentreY));
        yield return new Candidat(t.CentreX - w.Largeur / 2, c => new Trait(t.CentreX, t.Y, t.CentreX, t.Bas));
        foreach (var v in voisins)
        {
            yield return new Candidat(v.X, Guide: c => new Trait(v.X, Math.Min(v.Y, c.Y), v.X, Math.Max(v.Bas, c.Bas)));
            yield return new Candidat(v.Droite - w.Largeur,
                Guide: c => new Trait(v.Droite, Math.Min(v.Y, c.Y), v.Droite, Math.Max(v.Bas, c.Bas)));
            yield return new Candidat(v.CentreX - w.Largeur / 2,
                Guide: c => new Trait(v.CentreX, Math.Min(v.Y, c.Y), v.CentreX, Math.Max(v.Bas, c.Bas)));
            if (w.Y >= v.Bas || w.Bas <= v.Y) continue; // ne le longe pas
            yield return new Candidat(v.Droite + m, Cote: c => new Trait(v.Droite, MilieuY(v, c), c.X, MilieuY(v, c)));
            yield return new Candidat(v.X - m - w.Largeur, Cote: c => new Trait(c.Droite, MilieuY(v, c), v.X, MilieuY(v, c)));
        }
    }

    private static IEnumerable<Candidat> CandidatsY(Cadre w, Cadre t, List<Cadre> voisins, double m)
    {
        yield return new Candidat(t.Y + m,
            c => new Trait(t.X, c.Y, t.Droite, c.Y),
            c => new Trait(c.CentreX, t.Y, c.CentreX, c.Y));
        yield return new Candidat(t.Bas - m - w.Hauteur,
            c => new Trait(t.X, c.Bas, t.Droite, c.Bas),
            c => new Trait(c.CentreX, c.Bas, c.CentreX, t.Bas));
        yield return new Candidat(t.CentreY - w.Hauteur / 2, c => new Trait(t.X, t.CentreY, t.Droite, t.CentreY));
        foreach (var v in voisins)
        {
            yield return new Candidat(v.Y, Guide: c => new Trait(Math.Min(v.X, c.X), v.Y, Math.Max(v.Droite, c.Droite), v.Y));
            yield return new Candidat(v.Bas - w.Hauteur,
                Guide: c => new Trait(Math.Min(v.X, c.X), v.Bas, Math.Max(v.Droite, c.Droite), v.Bas));
            yield return new Candidat(v.CentreY - w.Hauteur / 2,
                Guide: c => new Trait(Math.Min(v.X, c.X), v.CentreY, Math.Max(v.Droite, c.Droite), v.CentreY));
            if (w.X >= v.Droite || w.Droite <= v.X) continue;
            yield return new Candidat(v.Bas + m, Cote: c => new Trait(MilieuX(v, c), v.Bas, MilieuX(v, c), c.Y));
            yield return new Candidat(v.Y - m - w.Hauteur, Cote: c => new Trait(MilieuX(v, c), c.Bas, MilieuX(v, c), v.Y));
        }
    }

    // Milieu de la partie commune aux deux cadres, pour y poser la cote.
    private static double MilieuY(Cadre a, Cadre b) => (Math.Max(a.Y, b.Y) + Math.Min(a.Bas, b.Bas)) / 2;
    private static double MilieuX(Cadre a, Cadre b) => (Math.Max(a.X, b.X) + Math.Min(a.Droite, b.Droite)) / 2;
}
