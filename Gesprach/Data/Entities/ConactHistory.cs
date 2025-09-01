using Gesprach.Common;
using static Gesprach.Common.Enums.FriendEnum;

namespace Gesprach.Data.Entities
{
    public class ConactHistory : BaseAuditableEntity
    {
        public int UserId { get; set; }
        public int? TargetUserId { get; set; }
        public FriendHistoryAction Action { get; set; }
        public virtual User User { get; set; }
        public virtual User TargetUser { get; set; }
    }
}
