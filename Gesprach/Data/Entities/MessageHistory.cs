using Gesprach.Common;
using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.Data.Entities
{
    public class MessageHistory : BaseAuditableEntity
    {
        public int UserId { get; set; }
        public int RoomId { get; set; }
        public int? MessageId { get; set; }
        public int? BundleMessageId { get; set; }
        public MessageHistoryAction Action { get; set; }
        public virtual User User { get; set; }
        public virtual Room Room { get; set; }
        public virtual Message Message { get; set; }
        public virtual BundleMessage BundleMessage { get; set; }
    }
}
