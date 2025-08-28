namespace Gesprach.WebSockets.WsModels.Message
{
    public class MessageAnchorSendEvent
    {
        public int RoomId { get; set; }
        public int UserId { get; set; }
        public int MessageAnchorId { get; set; }
        public List<int> TargetUserIds { get; set; } = new();
    }
}
