using System.Net;
using System.Security.Cryptography;

namespace Vitrine.Coeur;

/// <summary>Résultat d'une vérification : une version plus récente, rien (à jour), ou une erreur à afficher.</summary>
public sealed record Verification(VersionPubliee? Disponible, string? Erreur);

/// <summary>
/// Publications du dépôt sur l'API GitHub : une requête par jour à l'API publique, sans
/// authentification (dépôt public), puis le téléchargement de l'exe quand Léo l'installe.
/// </summary>
public sealed class SourceMiseAJour(HttpClient http, string racineApi = SourceMiseAJour.ApiGitHub)
{
    public const string ApiGitHub = "https://api.github.com";
    public const string Depot = "Epoustouflant/vitrine";
    public const string Injoignable = "GitHub injoignable : vérifie la connexion";
    private readonly string Api = $"{racineApi.TrimEnd('/')}/repos/{Depot}";

    public async Task<Verification> Verifier(Version actuelle, CancellationToken ct)
    {
        try
        {
            using var reponse = await http.SendAsync(Requete($"{Api}/releases/latest", "application/vnd.github+json"), ct);
            if (!reponse.IsSuccessStatusCode) return new Verification(null, Explication(reponse.StatusCode));
            var publiee = MiseAJour.Lire(await reponse.Content.ReadAsStringAsync(ct));
            if (publiee is null) return new Verification(null, $"Dernière version sans {MiseAJour.NomExe}");
            return new Verification(publiee.Version > actuelle ? publiee : null, null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return new Verification(null, Injoignable);
        }
    }

    /// <summary>
    /// Télécharge l'exe dans <paramref name="destination"/>, vérifié par sa taille et son empreinte
    /// SHA-256 quand GitHub la donne. Null si tout va bien ; sinon l'erreur, et rien n'est laissé.
    /// </summary>
    public async Task<string?> Telecharger(VersionPubliee exe, string destination, CancellationToken ct)
    {
        var partiel = destination + ".partiel";
        try
        {
            // GitHub redirige vers son stockage, que HttpClient suit.
            using var reponse = await http.SendAsync(
                Requete($"{Api}/releases/assets/{exe.IdFichier}", "application/octet-stream"),
                HttpCompletionOption.ResponseHeadersRead, ct);
            if (!reponse.IsSuccessStatusCode) return Explication(reponse.StatusCode);
            string sha;
            await using (var fichier = File.Create(partiel))
            using (var hachage = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                await using var flux = await reponse.Content.ReadAsStreamAsync(ct);
                var tampon = new byte[81920];
                int lus;
                while ((lus = await flux.ReadAsync(tampon, ct)) > 0)
                {
                    hachage.AppendData(tampon, 0, lus);
                    await fichier.WriteAsync(tampon.AsMemory(0, lus), ct);
                }
                sha = Convert.ToHexStringLower(hachage.GetHashAndReset());
            }
            if (new FileInfo(partiel).Length != exe.Taille || (exe.Sha256 is { } attendu && attendu != sha))
            {
                File.Delete(partiel);
                return "Téléchargement abîmé : réessaie";
            }
            File.Move(partiel, destination, overwrite: true);
            return null;
        }
        catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException
                                      || (e is TaskCanceledException && !ct.IsCancellationRequested))
        {
            try { File.Delete(partiel); } catch (IOException) { }
            return e is HttpRequestException or TaskCanceledException
                ? Injoignable
                : "Impossible d'écrire le nouvel exe à côté de l'ancien";
        }
    }

    private HttpRequestMessage Requete(string url, string accepte)
    {
        var requete = new HttpRequestMessage(HttpMethod.Get, url);
        requete.Headers.Accept.ParseAdd(accepte);
        requete.Headers.UserAgent.ParseAdd("Vitrine");
        requete.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        return requete;
    }

    private static string Explication(HttpStatusCode code) => code switch
    {
        HttpStatusCode.NotFound => "Aucune version publique sur GitHub : dépôt privé ou rien de publié",
        HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests =>
            "GitHub limite les vérifications : réessaie dans une heure",
        _ => "GitHub ne répond pas : réessaie plus tard",
    };
}
