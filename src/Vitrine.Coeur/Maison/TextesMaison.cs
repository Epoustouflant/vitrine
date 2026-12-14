using System.Globalization;

namespace Vitrine.Coeur.Maison;

/// <summary>Une lampe telle que la tuile la montre.</summary>
public sealed record EtatLampe(bool Allumee, bool Joignable, string Texte);

/// <summary>État de la connexion à Home Assistant.</summary>
public enum EtatConnexion
{
    SansJeton,
    AdresseInvalide,
    EnConnexion,
    Connectee,
    Injoignable,
    JetonRefuse,
}

/// <summary>Ce que les widgets Maison écrivent : textes courts, à la française.</summary>
public static class TextesMaison
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    public const string Inconnu = "—";

    public static string Temperature(EtatEntite? e) => e?.Valeur is { } v ? v.ToString("0.0", Fr) : Inconnu;

    public static string Pourcent(EtatEntite? e) => e?.Valeur is { } v ? $"{Math.Round(v, MidpointRounding.AwayFromZero).ToString("0", Fr)} %" : Inconnu;

    public static string Entier(EtatEntite? e) => e?.Valeur is { } v ? Math.Round(v, MidpointRounding.AwayFromZero).ToString("0", Fr) : Inconnu;

    public static EtatLampe Lampe(EtatEntite? e)
    {
        if (e is null) return new(false, false, "Introuvable");
        if (!e.Joignable) return new(false, false, "Injoignable");
        if (e.Etat != "on") return new(false, true, "Éteinte");
        if (e.Nombre("brightness") is not { } b) return new(true, true, "Allumée");
        var pourcent = Math.Clamp((int)Math.Round(b / 255 * 100, MidpointRounding.AwayFromZero), 1, 100);
        return new(true, true, $"{pourcent} %");
    }

    public static string Volet(EtatEntite? e)
    {
        if (e is null) return "Introuvable";
        if (!e.Joignable) return "Injoignable";
        var position = e.Nombre("current_position") is { } p ? $" {Math.Round(p):0} %" : "";
        return e.Etat switch
        {
            "opening" => "S'ouvre…" + position,
            "closing" => "Se ferme…" + position,
            "closed" => "Fermé",
            "open" when position != "" => "Ouvert à" + position,
            "open" => "Ouvert",
            var autre => autre,
        };
    }

    public static string Allumees(int nombre) => nombre switch
    {
        0 => "Aucune allumée",
        1 => "1 allumée",
        _ => $"{nombre} allumées",
    };

    /// <summary>Ce qui ne va pas avec la connexion et quoi faire ; null quand tout va bien.</summary>
    public static string? Connexion(EtatConnexion etat, TimeSpan? prochainEssai) => etat switch
    {
        EtatConnexion.SansJeton => "Jeton Home Assistant à saisir : clic droit › Réglages.",
        EtatConnexion.AdresseInvalide => "Adresse de Home Assistant invalide : la corriger dans les réglages.",
        EtatConnexion.JetonRefuse => "Jeton refusé par Home Assistant : en coller un neuf dans les réglages.",
        EtatConnexion.Injoignable when prochainEssai is { } d => $"Home Assistant injoignable : nouvel essai dans {Duree(d)}.",
        EtatConnexion.Injoignable => "Home Assistant injoignable.",
        EtatConnexion.EnConnexion => "Connexion à Home Assistant…",
        _ => null,
    };

    private static string Duree(TimeSpan d) => d.TotalSeconds < 60 ? $"{Math.Ceiling(d.TotalSeconds):0} s" : $"{Math.Ceiling(d.TotalMinutes):0} min";
}

/// <summary>L'adresse saisie dans les réglages (« http://192.168.1.48:8123 ») et celle de la WebSocket.</summary>
public static class AdresseHomeAssistant
{
    public const string ParDefaut = "http://192.168.1.48:8123";

    public static Uri? WebSocket(string saisie)
    {
        var texte = saisie.Trim();
        if (texte == "") return null;
        if (!texte.Contains("://")) texte = "http://" + texte;
        if (!Uri.TryCreate(texte, UriKind.Absolute, out var uri) || uri.Host == "") return null;
        var schema = uri.Scheme switch
        {
            "http" or "ws" => "ws",
            "https" or "wss" => "wss",
            _ => null,
        };
        if (schema is null) return null;
        return new UriBuilder(uri) { Scheme = schema, Path = "/api/websocket", Query = "", Port = uri.IsDefaultPort ? -1 : uri.Port }.Uri;
    }
}
