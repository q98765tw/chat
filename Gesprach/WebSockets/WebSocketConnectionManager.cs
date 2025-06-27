using System.Net.WebSockets;
using System.Text;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Net.NetworkInformation;

namespace Gesprach.WebSockets
{
    public class WebSocketConnectionManager
    {
        private readonly ConcurrentDictionary<string, WebSocketPack> _connections = new();

        public void AddConnection(string connectionId, WebSocketPack pack)
        {
            _connections[connectionId] = pack;
        }
        public bool AddWebSocket(WebSocketPack pack)
        {
            if (_connections.TryAdd(pack.ConnectionId.ToString(), pack))
            {
                AddConnection(pack.ConnectionId, pack);
                return true;
            }
            return false;
        }
        public async Task RemoveConnection(string connectionId,string reason)
        {
            if (connectionId == null)
            { 
                return;
            }
            _connections.TryRemove(connectionId, out WebSocketPack pack);
            if (pack != null)
            {
                await pack.WebSocket.CloseAsync(closeStatus: WebSocketCloseStatus.NormalClosure,
                                        statusDescription: $"Closed by the {reason}",
                                        cancellationToken: CancellationToken.None).ConfigureAwait(false);
            }
        }

        public IEnumerable<WebSocketPack> GetAllConnections() => _connections.Values;
    }
}
