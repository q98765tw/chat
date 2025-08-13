namespace Gesprach.WebSockets.WsModels
{
    public class FriendInviteAcceptedEvent
    {
        public int ReceiverId { get; set; } // 原邀請者
        public int AccepterId { get; set; } // 同意者
        public string AccepterName { get; set; } = string.Empty;
        public int RoomId { get; set; } // 房間ID
        public int? HistoryId { get; set; }
    }
}
