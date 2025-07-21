namespace Gesprach.WebSockets.WsModels
{
    public class NewFriendInviteEvent
    {
        public int ReceiverId { get; set; }
        public int InviterId { get; set; }
        public string InviterName { get; set; } = string.Empty;
    }
}
