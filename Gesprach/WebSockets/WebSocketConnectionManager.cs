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
        private readonly ILogger<WebSocketConnectionManager>? _logger;
        public WebSocketConnectionManager(ILogger<WebSocketConnectionManager> logger)
        {
            _logger = logger;
        }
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
        public async Task RemoveConnection(string connectionId, string reason)
        {
            if (string.IsNullOrWhiteSpace(connectionId)) return;
            if (!_connections.TryRemove(connectionId, out var pack)) return;

            var socket = pack.WebSocket;

            try
            {
                if (socket.State == WebSocketState.Open ||
                    socket.State == WebSocketState.CloseReceived ||
                    socket.State == WebSocketState.CloseSent)
                {
                    await socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        $"Closed by the {reason}",
                        CancellationToken.None
                    ).ConfigureAwait(false);
                }
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.LogWarning(ex, "WebSocket 已被釋放，ConnectionId: {ConnectionId}", connectionId);
            }
            catch (WebSocketException ex)
            {
                _logger?.LogWarning(ex, "WebSocket 關閉失敗，狀態：{State}, ConnectionId: {ConnectionId}", socket.State, connectionId);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "關閉 WebSocket 發生未預期錯誤，ConnectionId: {ConnectionId}");
            }
        }


        public IEnumerable<WebSocketPack> GetAllConnections() => _connections.Values;
    }
}
