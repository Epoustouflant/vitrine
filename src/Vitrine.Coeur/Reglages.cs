using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Vitrine.Coeur;

/// <summary>Réglages de Vitrine, retenus entre deux lancements (<see cref="Chemins.Reglages"/>).</summary>
public sealed class ReglagesVitrine
{
    public bool DemarrerAvecWindows { get; set; } = true;

    /// <summary>
    /// Vrai tant que les icônes du bureau de Windows sont masquées par Vitrine (dossiers), même
    /// Vitrine fermée : voir <see cref="Dossiers.GardeIcones"/>.
    /// </summary>
    public bool IconesMasqueesParVitrine { get; set; }

    /// <summary>Réglages de chaque widget, par <see cref="Modules.IWidget.Id"/>.</summary>
    public Dictionary<string, ReglagesWidget> Widgets { get; set; } = [];

    /// <summary>Plaque de l'étagère de verre (<see cref="Modules.Plaque"/>), par clé ; null : par défaut.</summary>
    public JsonObject? Etagere { get; set; }

    /// <summary>Réglages communs à plusieurs widgets (<see cref="Modules.Reglage.Partage"/>), par section puis par clé.</summary>
    public Dictionary<string, JsonObject> Partages { get; set; } = [];
}

/// <summary>
/// Ce que le socle retient d'un widget. <see cref="Options"/> appartient au widget : il y range ce
/// qu'il veut par <see cref="Modules.ContexteWidget.Lire{T}"/> et <see cref="Modules.ContexteWidget.Enregistrer{T}"/>.
/// </summary>
public sealed class ReglagesWidget
{
    public bool Allume { get; set; }
    public JsonObject? Options { get; set; }

    /// <summary>Valeurs choisies pour les réglages déclarés (<see cref="Modules.IWidget.Reglages"/>), par clé.</summary>
    public JsonObject? Reglages { get; set; }

    /// <summary>Place du widget sur le bureau (étagère et placement), s'il se pose.</summary>
    public Placement.PlacementWidget? Placement { get; set; }
}

/// <summary>Lecture et écriture du fichier de réglages, sans jamais perdre celui de l'utilisateur.</summary>
public sealed class MagasinReglages(string chemin, Journal? journal = null)
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Chemin => chemin;
    public ReglagesVitrine Actuels { get; private set; } = new();

    /// <summary>
    /// Charge le fichier. Absent : réglages par défaut. Illisible : mis de côté en
    /// <c>.illisible</c> (jamais écrasé) et réglages par défaut.
    /// </summary>
    public ReglagesVitrine Charger()
    {
        try
        {
            Actuels = JsonSerializer.Deserialize<ReglagesVitrine>(File.ReadAllText(chemin), Json) ?? new();
            Actuels.Widgets ??= [];
            Actuels.Partages ??= [];
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            Actuels = new();
        }
        catch (JsonException e)
        {
            journal?.Erreur("réglages", "fichier illisible, mis de côté", e);
            try
            {
                File.Move(chemin, chemin + ".illisible", overwrite: true);
            }
            catch (Exception d) when (d is IOException or UnauthorizedAccessException)
            {
            }
            Actuels = new();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            journal?.Erreur("réglages", "lecture impossible", e);
            Actuels = new();
        }
        return Actuels;
    }

    /// <summary>Écrit les réglages d'un coup (fichier provisoire puis remplacement).</summary>
    public void Enregistrer()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
            var provisoire = chemin + ".tmp";
            File.WriteAllText(provisoire, JsonSerializer.Serialize(Actuels, Json));
            File.Move(provisoire, chemin, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            journal?.Erreur("réglages", "écriture impossible", e);
        }
    }

    /// <summary>
    /// Où est rangée la valeur d'un réglage déclaré : les réglages du widget, ou sa section
    /// partagée (<see cref="Modules.Reglage.Partage"/>). Null s'il n'y en a pas encore et que
    /// <paramref name="creer"/> est faux.
    /// </summary>
    public JsonObject? ValeursDe(string id, Modules.Reglage reglage, bool creer = false)
    {
        if (reglage.Partage is { } section)
        {
            if (!Actuels.Partages.TryGetValue(section, out var partage) && creer)
                Actuels.Partages[section] = partage = [];
            return partage;
        }
        var widget = Widget(id);
        if (widget.Reglages is null && creer) widget.Reglages = [];
        return widget.Reglages;
    }

    /// <summary>Les réglages d'un widget, créés au besoin.</summary>
    public ReglagesWidget Widget(string id)
    {
        if (!Actuels.Widgets.TryGetValue(id, out var r))
            Actuels.Widgets[id] = r = new ReglagesWidget();
        return r;
    }
}
