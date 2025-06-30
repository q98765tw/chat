using Gesprach.Common.Enums;
using Newtonsoft.Json.Linq;
using System.Net.WebSockets;

namespace Gesprach.WebSockets
{
    public class WebSocketPack
    {
        public WebSocketPack(int userId, Guid userGuid, UserPlatform platform, string token)
        {
            UserId = userId;
            UserGuid = userGuid;
            Platform = platform;
            Token = token;
            CancellationTokenSource = new CancellationTokenSource(TimeSpan.FromHours(12));
            CancellationToken = CancellationTokenSource.Token;
            LastHeartbeat = DateTime.UtcNow;
        }
        /// <summary>
        /// 這條線的唯一連接ID
        /// </summary>
        public required string ConnectionId { get; init; }
        public int UserId { get; set; }
        public Guid UserGuid { get; init; }
        public UserPlatform Platform { get; init; }
        public string Token { get; init; }
        /// <summary>
        /// 真正的連線
        /// </summary>
        public required WebSocket WebSocket { get; set; }
        /// <summary>
        /// 最後活躍時間
        /// </summary>
        public DateTime LastHeartbeat { get; set; }
        private CancellationTokenSource CancellationTokenSource { get; }
        public CancellationToken CancellationToken { get; }
        public void Cancel() => CancellationTokenSource.Cancel();

    }
}
