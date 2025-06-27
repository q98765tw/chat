namespace Gesprach.WebSockets.WsModels
{
    public class KickByNewConnectionEvent
    {
        public string NewConnectionId { get; set; }
        public int UserId { get; set; }
    }
}
