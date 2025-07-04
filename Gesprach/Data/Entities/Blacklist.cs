using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class Blacklist : BaseAuditableEntity
    {
        public int UserId { get; set; }
        public int BlackUserId { get; set; }
        public virtual User BlackUser { get; set; }
        public virtual User User { get; set; }
    }
}
