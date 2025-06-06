using Gesprach.Common;
using System.Data;

namespace Gesprach.Data.Entities
{
    /// <summary>
    /// 管理員
    /// </summary>
    public class Admin : BaseAuditableEntity
    {
        /// <summary>
        /// 角色 ID
        /// </summary>
        public int RoleId { get; set; }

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
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 失敗登入次數
        /// </summary>
        public int FailedLoginAttempts { get; set; } = 0;

        /// <summary>
        /// 頭貼路徑
        /// </summary>
        public string? ImageUrl { get; set; }

        /// <summary>
        /// 最後登入IP
        /// </summary>
        public string? LastLoginIp { get; set; }

        /// <summary>
        /// 最後登入時間
        /// </summary>
        public DateTime? LastLoggingTime { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string? LastLoginAddress { get; set; }

        /// <summary>
        /// 備註
        /// </summary>
        public string? Remark { get; set; }

        /// <summary>
        /// 登入識別碼 每次登入刷新
        /// </summary>
        public Guid? AdminGuid { get; set; }

        /// <summary>
        /// 是否綁定 Google Auth 驗證器
        /// </summary>
        public bool IsGoogleAuthEnabled { get; set; } = false;

        /// <summary>
        /// Google Auth 秘鑰（密鑰）
        /// </summary>
        public string? GoogleAuthKey { get; set; }


        public virtual Role Role { get; set; }
    }
}
