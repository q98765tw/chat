namespace Gesprach.WebSockets.WsModels.Message
{
    public class MessageWithdrawnEvent
    {
        public int RoomId { get; set; }
        public int MessageId { get; set; }
        public int UserId { get; set; }
        public List<int> TargetUserIds { get; set; }
        public DateTime WithdrawTime { get; set; }
    }
}
