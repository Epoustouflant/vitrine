using System.Net.WebSockets;
using System.Text;

namespace Vitrine.Coeur.Maison;

/// <summary>
/// La vraie WebSocket de Home Assistant. Un ping toutes les 30 s, avec 20 s pour la réponse :
/// une connexion morte sans bruit (Wi-Fi coupé, PC sorti de veille) se voit et se relance.
/// </summary>
public sealed class CanalWebSocket : ICanal
{
    private readonly ClientWebSocket _socket = new();

    private CanalWebSocket()
    {
        _socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
        _socket.Options.KeepAliveTimeout = TimeSpan.FromSeconds(20);
    }

    public static async Task<ICanal> Ouvrir(Uri adresse, CancellationToken arret)
    {
        var canal = new CanalWebSocket();
        try
        {
            using var delai = CancellationTokenSource.CreateLinkedTokenSource(arret);
            delai.CancelAfter(TimeSpan.FromSeconds(15));
            await canal._socket.ConnectAsync(adresse, delai.Token);
            return canal;
        }
        catch (OperationCanceledException) when (!arret.IsCancellationRequested)
        {
            canal.Dispose();
            throw new TimeoutException("pas de réponse en 15 s");
        }
        catch
        {
            canal.Dispose();
            throw;
        }
    }

    public Task Envoyer(string texte, CancellationToken arret) =>
        _socket.SendAsync(Encoding.UTF8.GetBytes(texte), WebSocketMessageType.Text, endOfMessage: true, arret);

    public async Task<string?> Recevoir(CancellationToken arret)
    {
        var tampon = new byte[16 * 1024];
        using var message = new MemoryStream();
        while (true)
        {
            var recu = await _socket.ReceiveAsync(tampon, arret);
            if (recu.MessageType == WebSocketMessageType.Close) return null;
            message.Write(tampon, 0, recu.Count);
            if (recu.EndOfMessage) return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
        }
    }

    public void Dispose() => _socket.Dispose();
}
