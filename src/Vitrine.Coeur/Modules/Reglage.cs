using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Vitrine.Coeur.Modules;

/// <summary>
/// Groupes usuels du panneau de réglages, dans l'ordre où on les attend. Un widget peut en
/// nommer d'autres ; le panneau les montre dans l'ordre de leur premier réglage déclaré.
/// </summary>
public static class Groupes
{
    public const string Affichage = "Affichage";
    public const string Design = "Design";
    public const string Couleur = "Couleur";
    public const string Taille = "Taille";
    public const string Comportement = "Comportement";
}

/// <summary>
/// Un réglage qu'un widget déclare (<see cref="IWidget.Reglages"/>) : le socle en tire une ligne
/// du panneau de réglages (clic droit sur le widget), retient la valeur choisie, par widget, et la
/// rend au widget par <see cref="ContexteWidget.Valeur{T}"/>. Une valeur retenue invalide (hors
/// bornes, choix disparu, type changé) vaut le défaut : un widget peut donc faire évoluer ses
/// réglages sans craindre l'ancien fichier.
/// </summary>
public abstract class Reglage
{
    private protected Reglage(string cle, string nom, string groupe)
    {
        if (string.IsNullOrWhiteSpace(cle)) throw new ArgumentException("Clé de réglage vide");
        Cle = cle;
        Nom = nom;
        Groupe = groupe;
    }

    /// <summary>Clé stable dans le fichier de réglages (« largeur »). Ne change jamais.</summary>
    public string Cle { get; }

    /// <summary>Libellé court du panneau (« Largeur »).</summary>
    public string Nom { get; }

    /// <summary>Groupe du panneau (<see cref="Groupes"/>).</summary>
    public string Groupe { get; }

    /// <summary>Précision facultative, en infobulle.</summary>
    public string? Aide { get; init; }

    /// <summary>
    /// Nom d'une valeur commune à plusieurs widgets (« maison » : adresse et jeton de Home
    /// Assistant) ; null : propre au widget. Changée depuis un widget, elle vaut pour tous ceux qui
    /// déclarent la même clé dans la même section, et « Par défaut » d'un widget n'y touche pas.
    /// </summary>
    public string? Partage { get; init; }
}

/// <summary>Un réglage dont la valeur est de type <typeparamref name="T"/>.</summary>
public abstract class Reglage<T> : Reglage where T : notnull
{
    private protected Reglage(string cle, string nom, string groupe, T defaut) : base(cle, nom, groupe) => Defaut = defaut;

    public T Defaut { get; }

    /// <summary>Ramène une valeur dans les règles du réglage ; null si elle n'a pas de sens.</summary>
    public abstract T? Corriger(T valeur);

    /// <summary>La valeur retenue, ou le défaut si elle est absente ou invalide.</summary>
    internal T Lire(JsonNode? brut)
    {
        if (brut is null) return Defaut;
        try
        {
            var valeur = brut.Deserialize<T>();
            return valeur is null ? Defaut : Corriger(valeur) ?? Defaut;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            return Defaut;
        }
    }

    internal JsonNode Ecrire(T valeur) => JsonSerializer.SerializeToNode(Corriger(valeur) ?? Defaut)!;
}

/// <summary>Oui ou non : un interrupteur.</summary>
public sealed class ReglageInterrupteur(string cle, string nom, string groupe, bool defaut = false)
    : Reglage<bool>(cle, nom, groupe, defaut)
{
    public override bool Corriger(bool valeur) => valeur;
}

/// <summary>Une option parmi quelques-unes : des boutons côte à côte.</summary>
public sealed class ReglageChoix : Reglage<string>
{
    public ReglageChoix(string cle, string nom, string groupe, IReadOnlyList<Option> options, string defaut)
        : base(cle, nom, groupe, defaut)
    {
        if (options.Count == 0) throw new ArgumentException($"Réglage « {cle} » : aucune option");
        if (options.All(o => o.Valeur != defaut))
            throw new ArgumentException($"Réglage « {cle} » : le défaut « {defaut} » n'est pas une option");
        Options = options;
    }

    public IReadOnlyList<Option> Options { get; }

    public override string? Corriger(string valeur) => Options.Any(o => o.Valeur == valeur) ? valeur : null;
}

/// <summary>Une option d'un <see cref="ReglageChoix"/> : valeur retenue et libellé affiché.</summary>
public sealed record Option(string Valeur, string Nom);

/// <summary>Un nombre entre deux bornes, par pas : un curseur.</summary>
public sealed class ReglageNombre : Reglage<double>
{
    public ReglageNombre(string cle, string nom, string groupe, double defaut, double min, double max, double pas = 1,
        string unite = "")
        : base(cle, nom, groupe, defaut)
    {
        if (!(min < max) || !(pas > 0)) throw new ArgumentException($"Réglage « {cle} » : bornes ou pas invalides");
        if (defaut < min || defaut > max) throw new ArgumentException($"Réglage « {cle} » : défaut hors bornes");
        Min = min;
        Max = max;
        Pas = pas;
        Unite = unite;
    }

    public double Min { get; }
    public double Max { get; }
    public double Pas { get; }

    /// <summary>Unité affichée après la valeur (« px », « % ») ; vide pour aucune.</summary>
    public string Unite { get; }

    /// <summary>Ramenée entre les bornes et arrondie au pas le plus proche.</summary>
    public override double Corriger(double valeur)
    {
        if (double.IsNaN(valeur)) return Defaut;
        var crans = Math.Round((Math.Clamp(valeur, Min, Max) - Min) / Pas, MidpointRounding.AwayFromZero);
        return Math.Round(Math.Min(Min + crans * Pas, Max), 6);
    }

    /// <summary>La valeur comme le panneau l'affiche (« 640 px », « 0,8 »).</summary>
    public string Afficher(double valeur) =>
        valeur.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR")) + (Unite == "" ? "" : " " + Unite);
}

/// <summary>Une couleur « #RRGGBB », choisie dans un nuancier.</summary>
public sealed partial class ReglageCouleur : Reglage<string>
{
    /// <summary>Le nuancier par défaut, accordé au verre des maquettes (blanc, laiton, vert, bleu…).</summary>
    public static readonly IReadOnlyList<string> NuancierVitrine =
        ["#EEF1F5", "#D6B06E", "#7CE0B5", "#6EB8FF", "#B79CFF", "#FF8FA3", "#FFB020", "#FF6B5B"];

    public ReglageCouleur(string cle, string nom, string groupe, string defaut, IReadOnlyList<string>? nuancier = null)
        : base(cle, nom, groupe, Normaliser(defaut) ?? throw new ArgumentException($"Réglage « {cle} » : couleur « {defaut} » invalide"))
    {
        var liste = (nuancier ?? NuancierVitrine).Select(c => Normaliser(c)
            ?? throw new ArgumentException($"Réglage « {cle} » : couleur « {c} » invalide")).ToList();
        if (!liste.Contains(Defaut)) liste.Insert(0, Defaut);
        Nuancier = liste;
    }

    /// <summary>Les teintes proposées ; le défaut en fait toujours partie.</summary>
    public IReadOnlyList<string> Nuancier { get; }

    public override string? Corriger(string valeur) => Normaliser(valeur);

    private static string? Normaliser(string couleur)
    {
        var c = couleur.Trim();
        return Hexa().IsMatch(c) ? c.ToUpperInvariant() : null;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex Hexa();
}

/// <summary>Un texte court sur une ligne (titre, ville…).</summary>
public sealed class ReglageTexte(string cle, string nom, string groupe, string defaut = "", int longueurMax = 80)
    : Reglage<string>(cle, nom, groupe, defaut)
{
    public int LongueurMax => longueurMax;

    public override string Corriger(string valeur)
    {
        var t = valeur.Trim().ReplaceLineEndings(" ");
        return t.Length > longueurMax ? t[..longueurMax] : t;
    }
}

/// <summary>
/// Un secret (jeton, mot de passe) : un champ masqué. La valeur retenue est déjà chiffrée par le
/// panneau (DPAPI de Windows, pour l'utilisateur) : le fichier de réglages ne le montre jamais en
/// clair. Vide : pas encore saisi.
/// </summary>
public sealed class ReglageSecret(string cle, string nom, string groupe) : Reglage<string>(cle, nom, groupe, "")
{
    public override string Corriger(string valeur) => valeur.Trim();
}
