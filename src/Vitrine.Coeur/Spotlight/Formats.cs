using System.Globalization;

namespace Vitrine.Coeur.Spotlight;

/// <summary>Textes courts de la colonne de droite : taille d'un fichier, moment d'un événement.</summary>
public static class Formats
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>« 900 o », « 12 Ko », « 3,2 Mo », « 38 Mo », « 5 Go ».</summary>
    public static string Taille(long octets)
    {
        string[] unites = ["o", "Ko", "Mo", "Go", "To"];
        double valeur = octets;
        var i = 0;
        while (valeur >= 1024 && i < unites.Length - 1)
        {
            valeur /= 1024;
            i++;
        }
        var texte = i > 0 && valeur < 10
            ? Math.Round(valeur, 1).ToString("0.#", Francais)
            : Math.Round(valeur).ToString("0", Francais);
        return $"{texte} {unites[i]}";
    }

    /// <summary>Quand une chose a été faite : « il y a 2 h », « hier », « mar. », « 5 déc. ».</summary>
    public static string Depuis(DateTime quand, DateTime maintenant)
    {
        var ecart = maintenant - quand;
        if (ecart < TimeSpan.FromMinutes(1)) return "à l'instant";
        if (ecart < TimeSpan.FromHours(1)) return $"il y a {(int)ecart.TotalMinutes} min";
        if (quand.Date == maintenant.Date) return $"il y a {(int)ecart.TotalHours} h";
        if (quand.Date == maintenant.Date.AddDays(-1)) return "hier";
        if (quand.Date > maintenant.Date.AddDays(-7)) return quand.ToString("ddd", Francais);
        return Date(quand, maintenant);
    }

    /// <summary>Le jour d'une modification : « aujourd'hui », « hier », « 10 déc. ».</summary>
    public static string Jour(DateTime quand, DateTime maintenant)
    {
        if (quand.Date == maintenant.Date) return "aujourd'hui";
        if (quand.Date == maintenant.Date.AddDays(-1)) return "hier";
        return Date(quand, maintenant);
    }

    private static string Date(DateTime quand, DateTime maintenant) =>
        quand.ToString(quand.Year == maintenant.Year ? "d MMM" : "d MMM yyyy", Francais);
}
