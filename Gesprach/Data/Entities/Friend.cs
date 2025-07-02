using Gesprach.Common;
using static Gesprach.Common.Enums.FriendEnum;

namespace Gesprach.Data.Entities
{
    public class Friend : BaseAuditableEntity
    {
        /// <summary>
        /// 數字小的使用者ID
        /// </summary>
        public int UserIdA { get; set; }
        /// <summary>
        /// 數字大的使用者ID
        /// </summary>
        public int UserIdB { get; set; }
        /// <summary>
        /// 好友狀態
        /// </summary>
        public FriendStatus FriendStatus { get; set; } = 0;
        public virtual User UserA { get; set; }
        public virtual User UserB { get; set; }
    }
}
