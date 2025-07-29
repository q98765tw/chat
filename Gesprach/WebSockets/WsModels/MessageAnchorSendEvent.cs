namespace Gesprach.WebSockets.WsModels
{
    public class MessageAnchorSendEvent
    {
        public List<int> TargetUserIds { get; set; }
        public int RoomId { get; set; }
        public int UserId { get; set; }
        public int MessageAnchorId { get; set; }
    }
}
