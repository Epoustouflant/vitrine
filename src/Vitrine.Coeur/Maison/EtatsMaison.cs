using System.Globalization;
using System.Text.Json.Nodes;

namespace Vitrine.Coeur.Maison;

/// <summary>L'état d'une entité de Home Assistant à un instant : figé, partageable entre fils.</summary>
public sealed class EtatEntite(string etat, JsonObject attributs)
{
    private readonly JsonObject _attributs = (JsonObject)attributs.DeepClone();

    /// <summary>« on », « off », « 21.4 », « unavailable »…</summary>
    public string Etat { get; } = etat;

    /// <summary>L'état lu comme un nombre (capteur), ou null s'il n'en est pas un.</summary>
    public double? Valeur =>
        double.TryParse(Etat, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : null;

    /// <summary>Faux pour « unavailable » et « unknown » : l'appareil ne répond pas.</summary>
    public bool Joignable => Etat is not ("unavailable" or "unknown");

    public double? Nombre(string attribut)
    {
        lock (_attributs)
        {
            return _attributs[attribut] is JsonValue v && v.TryGetValue<double>(out var n) ? n : null;
        }
    }

    public string? Texte(string attribut)
    {
        lock (_attributs)
        {
            return _attributs[attribut] switch
            {
                null => null,
                JsonValue v when v.TryGetValue<string>(out var s) => s,
                JsonValue v when v.TryGetValue<bool>(out var b) => b ? "True" : "False",
                var n => n.ToJsonString(),
            };
        }
    }

    internal JsonObject Attributs()
    {
        lock (_attributs)
        {
            return (JsonObject)_attributs.DeepClone();
        }
    }
}

/// <summary>
/// Les états suivis, tenus à jour par les évènements de <c>subscribe_entities</c> : « a » (états
/// complets), « c » (changements : « + » ajoute ou remplace, « - » retire des attributs) et « r »
/// (entités retirées). Lu par l'interface pendant que le fil de réception écrit : verrouillé.
/// </summary>
public sealed class EtatsMaison
{
    private readonly Dictionary<string, EtatEntite> _etats = [];

    public EtatEntite? Lire(string entite)
    {
        lock (_etats)
        {
            return _etats.GetValueOrDefault(entite);
        }
    }

    public void Vider()
    {
        lock (_etats)
        {
            _etats.Clear();
        }
    }

    public void Appliquer(JsonObject evenement)
    {
        lock (_etats)
        {
            if (evenement["a"] is JsonObject ajouts)
                foreach (var (id, brut) in ajouts)
                    if (brut is JsonObject e)
                        _etats[id] = new EtatEntite(Chaine(e["s"]) ?? "unknown", e["a"] as JsonObject ?? []);

            if (evenement["c"] is JsonObject changements)
                foreach (var (id, brut) in changements)
                {
                    if (brut is not JsonObject c || !_etats.TryGetValue(id, out var avant)) continue;
                    var etat = avant.Etat;
                    var attributs = avant.Attributs();
                    if (c["+"] is JsonObject plus)
                    {
                        etat = Chaine(plus["s"]) ?? etat;
                        if (plus["a"] is JsonObject a)
                            foreach (var (cle, valeur) in a) attributs[cle] = valeur?.DeepClone();
                    }
                    if (c["-"] is JsonObject { } moins && moins["a"] is JsonArray retires)
                        foreach (var cle in retires) if (Chaine(cle) is { } k) attributs.Remove(k);
                    _etats[id] = new EtatEntite(etat, attributs);
                }

            if (evenement["r"] is JsonArray retirees)
                foreach (var id in retirees) if (Chaine(id) is { } k) _etats.Remove(k);
        }
    }

    private static string? Chaine(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}
