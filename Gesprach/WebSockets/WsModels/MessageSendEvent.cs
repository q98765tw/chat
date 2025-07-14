namespace Gesprach.WebSockets.WsModels
{
    public class MessageSendEvent
    {
        public List<int> SendUserId { get; set; }
        public int RoomId { get; set; }
        public string Content { get; set; }
    }
}
