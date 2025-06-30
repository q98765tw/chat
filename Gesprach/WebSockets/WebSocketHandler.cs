using Foundatio.Messaging;
using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Data.Entities;
using Gesprach.WebSockets;
using Gesprach.WebSockets.EventHandler;
using Gesprach.WebSockets.WsModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;

namespace Gesprach.WebSockets
{
    public class WebSocketHandler
    {
        private readonly WebSocketConnectionManager _manager;
        private readonly RealtimeEventHandler _eventHandler;
        private readonly ILogger<WebSocketHandler> _logger;

        public WebSocketHandler(WebSocketConnectionManager manager,
            RealtimeEventHandler eventHandler,
            ILogger<WebSocketHandler> logger)
        {
            _manager = manager;
            _eventHandler = eventHandler;
            _logger = logger;
        }

        public virtual async Task OnConnected(WebSocketPack pack)
        {
            if (!_manager.AddWebSocket(pack))
            {
                _logger.LogError($"加入 Socket 失敗, UserId: {pack.UserId}, ConnectionId: {pack.ConnectionId}");

                // 可能是connectionId重複之類的
                await OnDisconnected(pack);
                return;
            }

            await _eventHandler.KickByNewConnection(
                new KickByNewConnectionEvent
                {
                    NewConnectionId = pack.ConnectionId,
                    UserId = pack.UserId,
                    platform = pack.Platform
                }, pack.CancellationToken)
                .ConfigureAwait(false);
        }
        public virtual async Task OnDisconnected(WebSocketPack pack)
        {
            pack.Cancel();

            await _manager.RemoveConnection(pack.ConnectionId,"無法加入連線")
                .ConfigureAwait(false);

        }

        public async Task ReceiveLoopAndAutoRelease(WebSocketPack pack)
        {
            WebSocket socket = pack.WebSocket;

            while (socket.State == WebSocketState.Open)
            {
                try
                {
                    ArraySegment<byte> buffer = new(new byte[1024 * 4]);
                    string serializedMessage = null;
                    WebSocketReceiveResult result = null;

                    using (MemoryStream ms = new())
                    {
                        do
                        {
                            result = await socket.ReceiveAsync(buffer, pack.CancellationToken).ConfigureAwait(false);
                            ms.Write(buffer.Array, buffer.Offset, result.Count);
                        }
                        while (!result.EndOfMessage);

                        ms.Seek(0, SeekOrigin.Begin);

                        using StreamReader reader = new(ms, Encoding.UTF8);

                        serializedMessage = await reader.ReadToEndAsync().ConfigureAwait(false);
                    }

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var request = JsonConvert.DeserializeObject<WebSocketRequest>(serializedMessage);

                        if (request == null || !Enum.IsDefined(typeof(WebSocketTypeEnum), request.Type))
                        {
                            await SendErrorAsync(socket, "Invalid request format", request?.WebSocketId);
                            continue;
                        }

                        await ReceiveAsync(pack, request).ConfigureAwait(false);

                        continue;
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        try
                        {
                            await OnDisconnected(pack);
                        }
                        catch (WebSocketException)
                        {
                            throw; //let's not swallow any exception for now
                        }

                        return;
                    }
                }
                catch (WebSocketException ex)
                {
                    if (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely)
                    {
                        socket.Abort();
                    }

                    await OnDisconnected(pack);
                }
                catch (TaskCanceledException cancelEx)
                {
                    await OnDisconnected(pack);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"websocket close by error: {ex.Message}");

                    await OnDisconnected(pack);
                }
            }
        }
        public virtual async Task ReceiveAsync(WebSocketPack pack, WebSocketRequest request)
        {
            // 處理不同類型的 WebSocket 請求
            if (request.Type == WebSocketTypeEnum.ping)
            {
                Console.WriteLine($"收到 ping from {pack.UserId}");
                var socket = pack.WebSocket;
                pack.LastHeartbeat = DateTime.UtcNow;
                await SendResponseAsync(socket, "pong", request.WebSocketId);
            }

            if (request.Type == WebSocketTypeEnum.pong)
            {
                pack.LastHeartbeat = DateTime.UtcNow;
                Console.WriteLine($"收到 pong from {pack.UserId}");
            }
        }

        public async Task SendErrorAsync(WebSocket socket, string errorMessage, string websocketId)
        {
            var response = new WebSocketResponse
            {
                WebSocketId = websocketId,
                Success = false,
                Error = errorMessage
            };

            var json = JsonConvert.SerializeObject(response);
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public async Task SendResponseAsync(WebSocket socket, string message, string websocketId)
        {
            var response = new WebSocketResponse
            {
                WebSocketId = websocketId,
                Success = true,
                Data = JToken.FromObject(new { message }), // 將訊息包裝在 Data 中
            };
            var json = JsonConvert.SerializeObject(response);
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}
