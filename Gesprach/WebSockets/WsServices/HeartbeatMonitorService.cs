using System.Net.WebSockets;

namespace Gesprach.WebSockets.WsServices
{
    public class HeartbeatMonitorService : BackgroundService
    {
        private readonly WebSocketConnectionManager _connectionManager;
        private readonly TimeSpan _heartbeatTimeout = TimeSpan.FromSeconds(30);

        public HeartbeatMonitorService(WebSocketConnectionManager connectionManager)
        {
            _connectionManager = connectionManager;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    var now = DateTime.UtcNow;
                    foreach (var conn in _connectionManager.GetAllConnections())
                    {
                        if (now - conn.LastHeartbeat > _heartbeatTimeout)
                        {
                            await _connectionManager.RemoveConnection(conn.ConnectionId, "心跳逾時");
                        }
                    }

                    await Task.Delay(10000, stoppingToken);
                }
            }
            catch (TaskCanceledException)
            {
                // 服務停止時會取消 token，這是正常的，不需要額外處理
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "執行背景心跳檢查時發生錯誤");
            }
        }

    }
}
