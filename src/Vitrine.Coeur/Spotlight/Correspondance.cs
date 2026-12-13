using System.Globalization;

namespace Vitrine.Coeur.Spotlight;

/// <summary>Un morceau de texte, marqué s'il correspond à un terme cherché (affiché en laiton).</summary>
public readonly record struct Segment(string Texte, bool Marque);

/// <summary>
/// Comparaison d'un texte avec ce qui est tapé : termes séparés par des espaces, sans tenir compte
/// des majuscules ni des accents (« parametres » trouve « Paramètres »).
/// </summary>
public static class Correspondance
{
    private const CompareOptions Souple = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private static readonly CompareInfo Comparaison = CultureInfo.GetCultureInfo("fr-FR").CompareInfo;

    public static string[] Termes(string recherche) =>
        recherche.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Le texte découpé en morceaux, ceux qui correspondent à un terme marqués.</summary>
    public static IReadOnlyList<Segment> Segments(string texte, string recherche)
    {
        var marque = new bool[texte.Length];
        foreach (var terme in Termes(recherche))
        {
            var debut = 0;
            while (debut < texte.Length)
            {
                var i = Comparaison.IndexOf(texte.AsSpan(debut), terme, Souple, out var longueur);
                if (i < 0 || longueur == 0) break;
                Array.Fill(marque, true, debut + i, longueur);
                debut += i + longueur;
            }
        }

        var segments = new List<Segment>();
        var depart = 0;
        for (var i = 1; i <= texte.Length; i++)
        {
            if (i < texte.Length && marque[i] == marque[depart]) continue;
            segments.Add(new Segment(texte[depart..i], marque[depart]));
            depart = i;
        }
        return segments;
    }

    /// <summary>
    /// Null si un terme manque. Sinon plus petit = meilleur : le nom commence par la recherche en
    /// mot entier (0, « OBS Studio » pour « obs »), le nom commence par la recherche (1), un mot
    /// commence par le premier terme (2), le premier terme est au milieu d'un mot (3).
    /// </summary>
    public static int? Score(string nom, string recherche)
    {
        var termes = Termes(recherche);
        if (termes.Length == 0) return null;
        foreach (var terme in termes)
            if (Comparaison.IndexOf(nom, terme, Souple) < 0) return null;

        var entiere = recherche.Trim();
        if (Comparaison.IsPrefix(nom, entiere, Souple, out var longueurDebut))
            return longueurDebut == nom.Length || !char.IsLetterOrDigit(nom[longueurDebut]) ? 0 : 1;
        var debut = 0;
        while (debut < nom.Length)
        {
            var i = Comparaison.IndexOf(nom.AsSpan(debut), termes[0], Souple, out var longueur);
            if (i < 0 || longueur == 0) break;
            var position = debut + i;
            if (position == 0 || !char.IsLetterOrDigit(nom[position - 1])) return 2;
            debut = position + longueur;
        }
        return 3;
    }
}
