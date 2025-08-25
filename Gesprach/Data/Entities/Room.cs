using Gesprach.Common;
using static Gesprach.Common.Enums.RoomEnum;

namespace Gesprach.Data.Entities
{
    public class Room : BaseAuditableEntity
    {
        public RoomType Type { get; set; }
        public RoomState State { get; set; }
        public virtual ICollection<Message> Messages { get; set; }
        public virtual ICollection<RoomMember> RoomMembers { get; set; }
        public virtual ICollection<PinnedMessage> PinnedMessages { get; set; }

    }
}
