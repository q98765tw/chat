using Gesprach.Common;
using static Gesprach.Common.Enums.RoomEnum;

namespace Gesprach.Data.Entities
{
    public class RoomMember : BaseAuditableEntity
    {
        public int RoomId { get; set; }
        public int UserId { get; set; }
        /// <summary>
        /// 狀態
        /// </summary>
        public MemberState State { get; set; }
        /// <summary>
        /// 身分
        /// </summary>
        public MemberRule Rule { get; set; }
        /// <summary>
        /// 已讀錨點
        /// </summary>
        public int? LastMessageAnchor { get; set; }
        /// <summary>
        /// 釘選時間
        /// </summary>
        public DateTime? PinTime { get; set; }
        /// <summary>
        /// 刪除聊天紀錄時間
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        public virtual Room Room { get; set; }
        public virtual User User { get; set; }
    }
}
