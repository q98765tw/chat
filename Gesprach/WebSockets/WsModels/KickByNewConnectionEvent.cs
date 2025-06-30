using Gesprach.Common.Enums;

namespace Gesprach.WebSockets.WsModels
{
    public class KickByNewConnectionEvent
    {
        public string NewConnectionId { get; set; }
        public int UserId { get; set; }
        public UserPlatform platform { get; set; }
    }
}
