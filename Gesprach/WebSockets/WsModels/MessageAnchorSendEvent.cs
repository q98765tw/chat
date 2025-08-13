namespace Gesprach.WebSockets.WsModels
{
    public class MessageAnchorSendEvent
    {
        public int RoomId { get; set; }
        public int UserId { get; set; }
        public int MessageAnchorId { get; set; }
        public List<int> TargetUserIds { get; set; } = new();
        public int? HistoryId { get; set; }
    }
}
