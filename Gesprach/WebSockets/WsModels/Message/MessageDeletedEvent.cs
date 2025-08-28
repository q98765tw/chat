namespace Gesprach.WebSockets.WsModels.Message
{
    public class MessageDeletedEvent
    {
        public int RoomId { get; set; }
        public int MessageId { get; set; }
        public int UserId { get; set; }
        public DateTime DeleteTime { get; set; }
    }
}
