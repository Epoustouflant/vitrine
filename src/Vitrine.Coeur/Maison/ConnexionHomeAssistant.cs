using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vitrine.Coeur.Maison;

/// <summary>Un canal de messages texte (la WebSocket de Home Assistant ; factice en test).</summary>
public interface ICanal : IDisposable
{
    Task Envoyer(string texte, CancellationToken arret);

    /// <summary>Le message suivant ; null quand l'autre bout a fermé.</summary>
    Task<string?> Recevoir(CancellationToken arret);
}

/// <summary>
/// La connexion à Home Assistant par sa WebSocket : authentification par jeton, abonnement aux
/// seules entités suivies (<c>subscribe_entities</c> : Home Assistant pousse chaque changement,
/// rien n'est interrogé), appels de service, et reconnexion après une coupure (5 s, 10 s, 30 s,
/// puis chaque minute). Un jeton refusé arrête tout : il faut en saisir un autre.
///
/// Un fil de fond reçoit ; <see cref="Change"/> part de ce fil.
/// </summary>
public sealed class ConnexionHomeAssistant : IDisposable
{
    private static readonly TimeSpan[] Delais =
        [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1)];

    private readonly Uri _adresse;
    private readonly string _jeton;
    private readonly Func<Uri, CancellationToken, Task<ICanal>> _ouvrir;
    private readonly Func<TimeSpan, CancellationToken, Task> _attendre;
    private readonly CancellationTokenSource _arret = new();
    private readonly SemaphoreSlim _envoi = new(1, 1);
    private readonly EtatsMaison _etats = new();
    private readonly object _verrou = new();
    private string[] _suivies = [];
    private ICanal? _canal;
    private string[]? _abonnees;
    private int? _abonnement;
    private int _dernierId;
    private Task? _boucle;

    public ConnexionHomeAssistant(Uri adresse, string jeton, Func<Uri, CancellationToken, Task<ICanal>> ouvrir,
        Func<TimeSpan, CancellationToken, Task>? attendre = null)
    {
        _adresse = adresse;
        _jeton = jeton;
        _ouvrir = ouvrir;
        _attendre = attendre ?? ((d, arret) => Task.Delay(d, arret));
    }

    public EtatConnexion Etat { get; private set; } = EtatConnexion.EnConnexion;

    /// <summary>Délai avant le prochain essai, quand Home Assistant est injoignable.</summary>
    public TimeSpan? ProchainEssai { get; private set; }

    /// <summary>L'état de la connexion ou d'une entité suivie a changé (depuis un fil de fond).</summary>
    public event Action? Change;

    /// <summary>Petit mot pour le journal (coupure, refus) ; depuis un fil de fond.</summary>
    public event Action<string>? Note;

    public EtatEntite? Lire(string entite) => _etats.Lire(entite);

    /// <summary>Les entités suivies, triées.</summary>
    public IReadOnlyList<string> Suivies
    {
        get
        {
            lock (_verrou) return _suivies;
        }
    }

    /// <summary>Vrai une fois fermée (<see cref="Dispose"/>).</summary>
    public bool Fermee => _arret.IsCancellationRequested;

    public void Demarrer()
    {
        lock (_verrou)
        {
            _boucle ??= Task.Run(Boucle);
        }
    }

    /// <summary>Les entités à suivre ; l'abonnement est renouvelé s'il change.</summary>
    public void Suivre(IEnumerable<string> entites)
    {
        lock (_verrou)
        {
            _suivies = entites.Where(e => e != "").Distinct().Order(StringComparer.Ordinal).ToArray();
        }
        _ = Abonner();
    }

    /// <summary>Appelle un service (« light », « toggle ») sur des entités. Faux hors connexion.</summary>
    public async Task<bool> Appeler(string domaine, string service, IEnumerable<string> entites, JsonObject? donnees = null)
    {
        var message = new JsonObject
        {
            ["type"] = "call_service",
            ["domain"] = domaine,
            ["service"] = service,
            ["target"] = new JsonObject { ["entity_id"] = new JsonArray(entites.Select(e => (JsonNode?)e).ToArray()) },
        };
        if (donnees is not null) message["service_data"] = donnees;
        return await Envoyer(message, seulementConnectee: true);
    }

    private async Task Boucle()
    {
        var echecs = 0;
        while (!_arret.IsCancellationRequested)
        {
            Changer(EtatConnexion.EnConnexion, null);
            try
            {
                using var canal = await _ouvrir(_adresse, _arret.Token);
                var (refuse, connectee) = await Session(canal);
                if (refuse)
                {
                    Note?.Invoke("jeton refusé par Home Assistant");
                    Changer(EtatConnexion.JetonRefuse, null);
                    return;
                }
                if (connectee) echecs = 0;
                Note?.Invoke("connexion coupée");
            }
            catch (OperationCanceledException) when (_arret.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                Note?.Invoke($"injoignable : {e.Message}");
            }
            finally
            {
                lock (_verrou)
                {
                    _canal = null;
                    _abonnees = null;
                    _abonnement = null;
                }
            }

            if (_arret.IsCancellationRequested) return;
            var delai = Delais[Math.Min(echecs, Delais.Length - 1)];
            echecs++;
            Changer(EtatConnexion.Injoignable, delai);
            try
            {
                await _attendre(delai, _arret.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Mène une connexion ouverte jusqu'à sa fin : refusée, et si elle a été établie.</summary>
    private async Task<(bool Refuse, bool Connectee)> Session(ICanal canal)
    {
        var connectee = false;
        while (true)
        {
            var texte = await canal.Recevoir(_arret.Token);
            if (texte is null) return (false, connectee);
            JsonNode? lu;
            try
            {
                lu = JsonNode.Parse(texte);
            }
            catch (JsonException)
            {
                continue;
            }
            var messages = lu is JsonArray lot ? lot.OfType<JsonObject>() : lu is JsonObject seul ? [seul] : [];
            foreach (var message in messages)
            {
                switch ((string?)message["type"])
                {
                    case "auth_required":
                        await canal.Envoyer(new JsonObject { ["type"] = "auth", ["access_token"] = _jeton }.ToJsonString(), _arret.Token);
                        break;
                    case "auth_invalid":
                        return (true, connectee);
                    case "auth_ok":
                        connectee = true;
                        lock (_verrou) _canal = canal;
                        Changer(EtatConnexion.Connectee, null);
                        await Abonner();
                        break;
                    case "event":
                        if (message["event"] is JsonObject evenement && Entier(message["id"]) is { } id && id == AbonnementActuel())
                        {
                            _etats.Appliquer(evenement);
                            Signaler();
                        }
                        break;
                    case "result" when message["success"] is JsonValue v && v.TryGetValue<bool>(out var ok) && !ok:
                        Note?.Invoke($"refusé : {message["error"]?["message"]}");
                        break;
                }
            }
        }
    }

    private int? AbonnementActuel()
    {
        lock (_verrou) return _abonnement;
    }

    private async Task Abonner()
    {
        await _envoi.WaitAsync();
        try
        {
            ICanal canal;
            string[] voulues;
            int? ancien;
            lock (_verrou)
            {
                if (_canal is null || (_abonnees is not null && _abonnees.SequenceEqual(_suivies))) return;
                canal = _canal;
                voulues = _suivies;
                ancien = _abonnement;
                _abonnees = voulues;
                _abonnement = null;
            }
            if (ancien is { } a)
                await canal.Envoyer(new JsonObject { ["id"] = ++_dernierId, ["type"] = "unsubscribe_events", ["subscription"] = a }.ToJsonString(), _arret.Token);
            // Sans entité, Home Assistant enverrait tout : on ne s'abonne pas.
            if (voulues.Length == 0) return;
            var id = ++_dernierId;
            lock (_verrou) _abonnement = id;
            await canal.Envoyer(new JsonObject
            {
                ["id"] = id,
                ["type"] = "subscribe_entities",
                ["entity_ids"] = new JsonArray(voulues.Select(e => (JsonNode?)e).ToArray()),
            }.ToJsonString(), _arret.Token);
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or IOException
                                      or System.Net.WebSockets.WebSocketException or InvalidOperationException)
        {
            // La réception verra la coupure et relancera.
        }
        finally
        {
            _envoi.Release();
        }
    }

    private async Task<bool> Envoyer(JsonObject message, bool seulementConnectee)
    {
        try
        {
            await _envoi.WaitAsync(_arret.Token);
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
        {
            return false;
        }
        try
        {
            ICanal? canal;
            lock (_verrou) canal = _canal;
            if (canal is null && seulementConnectee) return false;
            message["id"] = ++_dernierId;
            await canal!.Envoyer(message.ToJsonString(), _arret.Token);
            return true;
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or IOException
                                      or System.Net.WebSockets.WebSocketException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            _envoi.Release();
        }
    }

    private static int? Entier(JsonNode? n) => n is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;

    private void Changer(EtatConnexion etat, TimeSpan? prochainEssai)
    {
        Etat = etat;
        ProchainEssai = prochainEssai;
        Signaler();
    }

    private void Signaler()
    {
        try
        {
            Change?.Invoke();
        }
        catch
        {
            // Un abonné en panne ne coupe pas la réception.
        }
    }

    public void Dispose()
    {
        if (_arret.IsCancellationRequested) return;
        Change = null;
        Note = null;
        _arret.Cancel();
        lock (_verrou) _canal?.Dispose();
    }
}
