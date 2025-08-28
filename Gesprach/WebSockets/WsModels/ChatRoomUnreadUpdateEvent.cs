namespace Gesprach.WebSockets.WsModels
{
    public class ChatRoomUnreadUpdateEvent
    {
        public int RoomId { get; set; }
        public int Unread { get; set; }
    }
}
