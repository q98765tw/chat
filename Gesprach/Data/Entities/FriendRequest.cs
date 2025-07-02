using Gesprach.Common;
using static Gesprach.Common.Enums.FriendEnum;

namespace Gesprach.Data.Entities
{
    /// <summary>
    /// 好友邀請
    /// </summary>
    public class FriendRequest : BaseAuditableEntity
    {
        /// <summary>
        /// 發起請求的使用者ID
        /// </summary>
        public int SenderUserId { get; set; }
        /// <summary>
        /// 接收請求的使用者ID
        /// </summary>
        public int ReceiverUserId { get; set; }
        /// <summary>
        /// 邀請好友狀態
        /// </summary>
        public InviteFriendType InviteFriendType { get; set; } = InviteFriendType.pending; // 預設為等待中

        public virtual User SenderUser { get; set; }
        public virtual User ReceiverUser { get; set; }
    }
}
