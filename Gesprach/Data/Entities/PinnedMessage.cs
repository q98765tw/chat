using Foundatio.Messaging;
using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class PinnedMessage : BaseAuditableEntity
    {
        public int RoomId { get; set; }
        public int MessageId { get; set; }
        public int UserId { get; set; }
        public bool IsPinned { get; set; }

        public virtual Room Room { get; set; }
        public virtual Message Message { get; set; }
        public virtual User User { get; set; }
    }
}
