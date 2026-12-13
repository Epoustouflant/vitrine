namespace Vitrine.Coeur;

[Flags]
public enum Modificateurs : uint
{
    Aucun = 0,
    Alt = 0x1,
    Ctrl = 0x2,
    Maj = 0x4,
    Win = 0x8,
}

/// <summary>
/// Un raccourci clavier global, écrit comme on le lit (« Ctrl+Alt+V », « Alt+Espace »).
/// <see cref="Touche"/> est le code de touche virtuelle de Windows, prêt pour RegisterHotKey.
/// </summary>
public sealed record Raccourci(Modificateurs Modificateurs, uint Touche)
{
    private static readonly Dictionary<string, Modificateurs> NomsModificateurs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = Modificateurs.Ctrl,
        ["Alt"] = Modificateurs.Alt,
        ["Maj"] = Modificateurs.Maj,
        ["Shift"] = Modificateurs.Maj,
        ["Win"] = Modificateurs.Win,
    };

    private static readonly Dictionary<string, uint> NomsTouches = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Espace"] = 0x20,
        ["Space"] = 0x20,
        ["Entrée"] = 0x0D,
        ["Echap"] = 0x1B,
        ["Échap"] = 0x1B,
        ["Tab"] = 0x09,
    };

    /// <exception cref="FormatException">Texte illisible ou sans modificateur.</exception>
    public static Raccourci Lire(string texte)
    {
        var morceaux = texte.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (morceaux.Length < 2)
            throw new FormatException($"Raccourci « {texte} » : il faut au moins un modificateur et une touche");
        var modificateurs = Modificateurs.Aucun;
        foreach (var nom in morceaux[..^1])
        {
            if (!NomsModificateurs.TryGetValue(nom, out var m))
                throw new FormatException($"Raccourci « {texte} » : modificateur inconnu « {nom} »");
            modificateurs |= m;
        }
        return new Raccourci(modificateurs, LireTouche(morceaux[^1], texte));
    }

    private static uint LireTouche(string nom, string texte)
    {
        if (NomsTouches.TryGetValue(nom, out var touche)) return touche;
        if (nom.Length == 1 && char.IsAsciiLetterOrDigit(nom[0])) return char.ToUpperInvariant(nom[0]);
        if (nom.Length is 2 or 3 && (nom[0] is 'F' or 'f') && int.TryParse(nom[1..], out var n) && n is >= 1 and <= 24)
            return (uint)(0x70 + n - 1);
        throw new FormatException($"Raccourci « {texte} » : touche inconnue « {nom} »");
    }

    public override string ToString()
    {
        var noms = new List<string>();
        if (Modificateurs.HasFlag(Modificateurs.Ctrl)) noms.Add("Ctrl");
        if (Modificateurs.HasFlag(Modificateurs.Alt)) noms.Add("Alt");
        if (Modificateurs.HasFlag(Modificateurs.Maj)) noms.Add("Maj");
        if (Modificateurs.HasFlag(Modificateurs.Win)) noms.Add("Win");
        noms.Add(Touche switch
        {
            0x20 => "Espace",
            0x0D => "Entrée",
            0x1B => "Échap",
            0x09 => "Tab",
            >= 0x70 and <= 0x87 => $"F{Touche - 0x70 + 1}",
            _ => ((char)Touche).ToString(),
        });
        return string.Join('+', noms);
    }
}
