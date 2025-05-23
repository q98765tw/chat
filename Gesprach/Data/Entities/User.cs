using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class User : BaseAuditableEntity
    {
        /// <summary>
        /// 頭像
        /// </summary>
        public string Avatar { get; set; }

        /// <summary>
        /// 公司ID
        /// </summary>
        public int CustomerID { get; set; }

        /// <summary>
        /// 部門ID
        /// </summary>
        public int DeptID { get; set; }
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
        public string? NickName { get; set; }

        /// <summary>
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 失敗登入次數
        /// </summary>
        public int FailedLoginAttempts { get; set; } = 0;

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
        public Guid? LoginGuid { get; set; }
    }
}
