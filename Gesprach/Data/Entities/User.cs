using Gesprach.Common;
using Gesprach.Common.Enums;

namespace Gesprach.Data.Entities
{
    public class User : BaseAuditableEntity
    {
        /// <summary>
        /// 頭像
        /// </summary>
        public string Avatar { get; set; }

        /// <summary>
        /// 帳號
        /// </summary>
        public string Account { get; set; }

        /// <summary>
        /// 密碼
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 暱稱
        /// </summary>
        public string NickName { get; set; }

        /// <summary>
        /// 好友數量
        /// </summary>
        public int FriendNumber { get; set; } = 0;

        /// <summary>
        /// 性別
        /// </summary>
        public Gender Gender { get; set; }

        /// <summary>
        /// 國碼
        /// </summary>
        public CountryCode? CountryCode { get; set; }

        /// <summary>
        /// 手機號碼
        /// </summary>
        public string? PhoneNumber { get; set; }

        /// <summary>
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 是否為後台手動凍結or自己刪除帳號
        /// </summary>
        public bool IsManuallyDisabled { get; set; } = false;

        /// <summary>
        /// 失敗登入次數
        /// </summary>
        public int FailedLoginAttempts { get; set; } = 0;

        /// <summary>
        /// 帳號鎖定結束時間
        /// </summary>
        public DateTime? LockoutEnd { get; set; } = null;

        /// <summary>
        /// 最後登入時間
        /// </summary>
        public DateTime? LastLoginTime { get; set; }
        /// <summary>
        /// 最後登入IP
        /// </summary>
        public string? LastLoginIP { get; set; }
        /// <summary>
        /// 備註
        /// </summary>
        public string? Note { get; set; }

        // 登入識別碼（網頁端）
        public Guid? WebLoginGuid { get; set; }

        // 登入識別碼（App端）
        public Guid? AppLoginGuid { get; set; }

        // Friend 雙向關係（數字小A / 數字大B）
        public virtual ICollection<Friend> FriendRelationsAsUserA { get; set; }
        public virtual ICollection<Friend> FriendRelationsAsUserB { get; set; }

        // ConactHistory 發起方 / 對象方
        public virtual ICollection<ConactHistory> ConactActionsAsInitiator { get; set; }
        public virtual ICollection<ConactHistory> ConactActionsAsTarget { get; set; }

        // FriendRequest 發送 / 接收方
        public virtual ICollection<FriendRequest> FriendRequestsSent { get; set; }
        public virtual ICollection<FriendRequest> FriendRequestsReceived { get; set; }

        // Blacklist 黑名單（黑名單使用者 / 被黑名單使用者）
        public virtual ICollection<Blacklist> BlacklistBlackUsers { get; set; }
        public virtual ICollection<Blacklist> BlacklistUsers { get; set; }

        public virtual ICollection<RoomMember> RoomMembers { get; set; }
        public virtual ICollection<PinnedMessage> PinnedMessages { get; set; }

    }
}
