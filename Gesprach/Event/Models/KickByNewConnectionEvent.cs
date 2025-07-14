using Gesprach.Common.Enums;

namespace Gesprach.Event.Models
{
    public class KickByNewConnectionEvent : IEvent
    {
        public string NewConnectionId { get; set; }
        public int UserId { get; set; }
        public UserPlatform Platform { get; set; }
    }
}
