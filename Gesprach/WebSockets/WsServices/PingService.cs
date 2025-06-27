using System.Net.WebSockets;
using System.Text;

namespace Gesprach.WebSockets.WsServices
{
    public class PingService : BackgroundService
    {
        private readonly WebSocketConnectionManager _connectionManager;

        public PingService(WebSocketConnectionManager connectionManager)
        {
            _connectionManager = connectionManager;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    var pingBytes = Encoding.UTF8.GetBytes("ping");

                    foreach (var conn in _connectionManager.GetAllConnections())
                    {
                        if (conn.WebSocket.State == WebSocketState.Open)
                        {
                            Console.WriteLine($"送 ping to {conn.UserId}");

                            try
                            {
                                await conn.WebSocket.SendAsync(new ArraySegment<byte>(pingBytes), WebSocketMessageType.Text, true, stoppingToken);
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
