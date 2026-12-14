using System.Text.Json.Nodes;
using System.Threading.Channels;
using Vitrine.Coeur.Maison;

namespace Vitrine.Tests.Maison;

/// <summary>Un canal WebSocket factice : ce que Vitrine envoie, ce que « Home Assistant » répond.</summary>
public sealed class CanalFactice : ICanal
{
    private readonly Channel<string?> _entrant = Channel.CreateUnbounded<string?>();
    private readonly Channel<JsonObject> _sortant = Channel.CreateUnbounded<JsonObject>();

    public bool Ferme { get; private set; }

    public void Repondre(string json) => _entrant.Writer.TryWrite(json);

    /// <summary>Home Assistant coupe la connexion.</summary>
    public void Couper() => _entrant.Writer.TryWrite(null);

    /// <summary>Le prochain message envoyé par Vitrine (2 s au plus).</summary>
    public async Task<JsonObject> Recu()
    {
        using var delai = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        return await _sortant.Reader.ReadAsync(delai.Token);
    }

    public bool RienRecu() => !_sortant.Reader.TryPeek(out _);

    public Task Envoyer(string texte, CancellationToken arret)
    {
        _sortant.Writer.TryWrite(JsonNode.Parse(texte)!.AsObject());
        return Task.CompletedTask;
    }

    public async Task<string?> Recevoir(CancellationToken arret) => await _entrant.Reader.ReadAsync(arret);

    public void Dispose() => Ferme = true;
}

public sealed class ConnexionHomeAssistantTests
{
    private static readonly Uri Adresse = new("ws://ha:8123/api/websocket");
    private readonly Channel<CanalFactice> _canaux = Channel.CreateUnbounded<CanalFactice>();
    private readonly List<TimeSpan> _attentes = [];
    private readonly SemaphoreSlim _attenteLibre = new(0);
    private bool _injoignable;

    private ConnexionHomeAssistant Connexion(string jeton = "jeton") => new(Adresse, jeton, Ouvrir, Attendre);

    private Task<ICanal> Ouvrir(Uri adresse, CancellationToken arret)
    {
        if (_injoignable) throw new System.Net.WebSockets.WebSocketException("refusé");
        var canal = new CanalFactice();
        _canaux.Writer.TryWrite(canal);
        return Task.FromResult<ICanal>(canal);
    }

    private async Task Attendre(TimeSpan duree, CancellationToken arret)
    {
        lock (_attentes) _attentes.Add(duree);
        await _attenteLibre.WaitAsync(arret);
    }

    private async Task<CanalFactice> CanalOuvert()
    {
        using var delai = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        return await _canaux.Reader.ReadAsync(delai.Token);
    }

    private static async Task Attendre(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition());
    }

    /// <summary>Ouvre, s'authentifie et rend le canal avec la demande d'abonnement reçue.</summary>
    private async Task<(CanalFactice Canal, JsonObject Abonnement)> Connecter(ConnexionHomeAssistant connexion)
    {
        connexion.Suivre(["sensor.co2"]);
        connexion.Demarrer();
        var canal = await CanalOuvert();
        canal.Repondre("""{"type":"auth_required","ha_version":"2026.12.0"}""");
        var auth = await canal.Recu();
        Assert.Equal("auth", (string?)auth["type"]);
        canal.Repondre("""{"type":"auth_ok"}""");
        return (canal, await canal.Recu());
    }

    [Fact]
    public async Task Elle_s_authentifie_avec_le_jeton_puis_s_abonne_aux_seules_entites_suivies()
    {
        using var connexion = Connexion("secret");
        connexion.Suivre(["sensor.co2", "light.chevet"]);
        connexion.Demarrer();
        var canal = await CanalOuvert();

        canal.Repondre("""{"type":"auth_required"}""");
        var auth = await canal.Recu();
        Assert.Equal("secret", (string?)auth["access_token"]);
        canal.Repondre("""{"type":"auth_ok"}""");
        var abonnement = await canal.Recu();

        Assert.Equal("subscribe_entities", (string?)abonnement["type"]);
        Assert.Equal(["light.chevet", "sensor.co2"], abonnement["entity_ids"]!.AsArray().Select(n => (string)n!).Order());
        Assert.Equal(EtatConnexion.Connectee, connexion.Etat);
    }

    [Fact]
    public async Task Les_etats_pousses_par_l_abonnement_sont_lisibles_et_signales()
    {
        using var connexion = Connexion();
        connexion.Suivre(["sensor.co2"]);
        var changements = 0;
        connexion.Change += () => Interlocked.Increment(ref changements);
        var (canal, abonnement) = await Connecter(connexion);
        var id = (int)abonnement["id"]!;
        var avant = changements;

        canal.Repondre("{\"id\":" + id + ""","type":"event","event":{"a":{"sensor.co2":{"s":"922","a":{}}}}}""");

        await Attendre(() => connexion.Lire("sensor.co2")?.Etat == "922");
        await Attendre(() => changements > avant);
    }

    [Fact]
    public async Task Un_jeton_refuse_arrete_sans_reessayer()
    {
        using var connexion = Connexion();
        connexion.Demarrer();
        var canal = await CanalOuvert();
        canal.Repondre("""{"type":"auth_required"}""");
        await canal.Recu();

        canal.Repondre("""{"type":"auth_invalid","message":"Invalid access"}""");

        await Attendre(() => connexion.Etat == EtatConnexion.JetonRefuse);
        await Task.Delay(50);
        Assert.Empty(_attentes);
        Assert.True(canal.Ferme);
    }

    [Fact]
    public async Task Une_coupure_fait_reessayer_apres_un_delai_qui_s_allonge_puis_revient_au_debut()
    {
        using var connexion = Connexion();
        var (canal, _) = await Connecter(connexion);
        _injoignable = true;

        canal.Couper();
        await Attendre(() => _attentes.Count == 1);
        Assert.Equal(EtatConnexion.Injoignable, connexion.Etat);
        Assert.Equal(TimeSpan.FromSeconds(5), connexion.ProchainEssai);
        _attenteLibre.Release();
        await Attendre(() => _attentes.Count == 2);
        Assert.True(_attentes[1] > _attentes[0]);

        _injoignable = false;
        _attenteLibre.Release();
        var nouveau = await CanalOuvert();
        nouveau.Repondre("""{"type":"auth_required"}""");
        await nouveau.Recu();
        nouveau.Repondre("""{"type":"auth_ok"}""");
        await nouveau.Recu();
        await Attendre(() => connexion.Etat == EtatConnexion.Connectee);

        nouveau.Couper();
        await Attendre(() => _attentes.Count == 3);
        Assert.Equal(TimeSpan.FromSeconds(5), _attentes[2]);
    }

    [Fact]
    public async Task Les_delais_plafonnent_a_une_minute()
    {
        using var connexion = Connexion();
        _injoignable = true;
        connexion.Demarrer();
        for (var i = 1; i <= 7; i++)
        {
            await Attendre(() => _attentes.Count == i);
            _attenteLibre.Release();
        }
        Assert.Equal(TimeSpan.FromMinutes(1), _attentes[^1]);
    }

    [Fact]
    public async Task Une_entite_ajoutee_en_cours_de_route_renouvelle_l_abonnement()
    {
        using var connexion = Connexion();
        connexion.Suivre(["sensor.co2"]);
        var (canal, abonnement) = await Connecter(connexion);
        canal.Repondre($$"""{"id":{{(int)abonnement["id"]!}},"type":"result","success":true}""");

        connexion.Suivre(["sensor.co2", "cover.volet"]);

        var desabonnement = await canal.Recu();
        Assert.Equal("unsubscribe_events", (string?)desabonnement["type"]);
        Assert.Equal((int)abonnement["id"]!, (int)desabonnement["subscription"]!);
        var nouveau = await canal.Recu();
        Assert.Equal("subscribe_entities", (string?)nouveau["type"]);
        Assert.Equal(2, nouveau["entity_ids"]!.AsArray().Count);
    }

    [Fact]
    public async Task Suivre_les_memes_entites_ne_renvoie_rien()
    {
        using var connexion = Connexion();
        connexion.Suivre(["sensor.co2"]);
        var (canal, _) = await Connecter(connexion);

        connexion.Suivre(["sensor.co2"]);

        await Task.Delay(50);
        Assert.True(canal.RienRecu());
    }

    [Fact]
    public async Task Un_appel_de_service_part_avec_un_identifiant_neuf_et_ses_cibles()
    {
        using var connexion = Connexion();
        var (canal, abonnement) = await Connecter(connexion);

        await connexion.Appeler("light", "turn_on", ["light.chevet"], new JsonObject { ["brightness_step_pct"] = 10 });

        var appel = await canal.Recu();
        Assert.Equal("call_service", (string?)appel["type"]);
        Assert.Equal("light", (string?)appel["domain"]);
        Assert.Equal("turn_on", (string?)appel["service"]);
        Assert.Equal("light.chevet", (string?)appel["target"]!["entity_id"]![0]);
        Assert.Equal(10, (int)appel["service_data"]!["brightness_step_pct"]!);
        Assert.True((int)appel["id"]! > (int)abonnement["id"]!);
    }

    [Fact]
    public async Task Un_appel_sans_connexion_est_ignore_sans_erreur()
    {
        using var connexion = Connexion();
        Assert.False(await connexion.Appeler("cover", "stop_cover", ["cover.volet"]));
    }

    [Fact]
    public async Task Fermer_la_connexion_ferme_le_canal_et_arrete_les_essais()
    {
        var connexion = Connexion();
        var (canal, _) = await Connecter(connexion);

        connexion.Dispose();

        await Attendre(() => canal.Ferme);
        await Task.Delay(50);
        Assert.Empty(_attentes);
    }
}
