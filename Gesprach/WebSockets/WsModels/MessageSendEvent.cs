using Gesprach.Common.Enums;

namespace Gesprach.WebSockets.WsModels
{
    public class MessageSendEvent
    {
        public List<int> TargetUserIds { get; set; }
        public int RoomId { get; set; }
        public string Content { get; set; }
        public string FileUrl { get; set; }
        public DateTime Create { get; set; }
        public WebSocketTypeEnum MessageType { get; set; }
    }
}
