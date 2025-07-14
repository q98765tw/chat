using Gesprach.Common.Enums;
using System.Net.WebSockets;
using System.Text;

namespace Gesprach.WebSockets.WsServices
{
    public class PingService : BackgroundService
    {
        private readonly WebSocketConnectionManager _connectionManager;
        private readonly WebSocketHandler _handler;
        private readonly IWebSocketResponseSender _responseSender;

        public PingService(WebSocketConnectionManager connectionManager, WebSocketHandler handler, IWebSocketResponseSender responseSender)
        {
            _connectionManager = connectionManager;
            _handler = handler;
            _responseSender = responseSender;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    foreach (var conn in _connectionManager.GetAllConnections())
                    {
                        if (conn.WebSocket.State == WebSocketState.Open)
                        {
                            Console.WriteLine($"送 ping to {conn.UserId}");
                            try
                            {
                                await _responseSender.SendResponseAsync(conn.WebSocket,"ping","ping-ws", WebSocketTypeEnum.ping);
                            }
                            catch (WebSocketException ex)
                            {
                                Console.WriteLine($"WebSocket 發送失敗: {ex.Message}");
                                // 你可以在這裡移除連線或標記為已中斷
                            }
                        }
                    }

                    await Task.Delay(10000, stoppingToken);
                }
            }
            catch (TaskCanceledException)
            {
                // 服務被停止時發生，是正常現象
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "Ping 背景服務發生錯誤");
            }
        }
    }
}
