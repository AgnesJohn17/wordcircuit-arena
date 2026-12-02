using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace WordCircuit.Arena.Api;

/// <summary>One-way WebSocket notifications; clients GET a fresh public snapshot.</summary>
public sealed class LiveRooms
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, WebSocket>> _rooms = new();

    public async Task Listen(Guid room, WebSocket socket, CancellationToken cancellation)
    {
        var connection = Guid.NewGuid();
        var peers = _rooms.GetOrAdd(room, _ => new ConcurrentDictionary<Guid, WebSocket>());
        peers[connection] = socket;
        try
        {
            var buffer = new byte[256];
            while (socket.State == WebSocketState.Open && !cancellation.IsCancellationRequested)
            {
                var received = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation);
                if (received.MessageType == WebSocketMessageType.Close) break;
                // Read-only protocol; no gameplay commands are accepted via WebSockets.
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
        finally
        {
            peers.TryRemove(connection, out _);
            if (peers.IsEmpty) _rooms.TryRemove(room, out _);
            if (socket.State == WebSocketState.Open)
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
            socket.Dispose();
        }
    }

    public async Task Updated(Guid room)
    {
        if (!_rooms.TryGetValue(room, out var peers)) return;
        var payload = Encoding.UTF8.GetBytes("{\"type\":\"game_updated\"}");
        foreach (var (id, socket) in peers)
        {
            if (socket.State != WebSocketState.Open) { peers.TryRemove(id, out _); continue; }
            try { await socket.SendAsync(new ArraySegment<byte>(payload), WebSocketMessageType.Text, true, CancellationToken.None); }
            catch (WebSocketException) { peers.TryRemove(id, out _); }
            catch (ObjectDisposedException) { peers.TryRemove(id, out _); }
        }
    }
}
