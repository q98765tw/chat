namespace Gesprach.Dtos.Reponse.Auth
{
    public class AdminPageItemResponse
    {
        /// <summary>
        /// Admin ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 暱稱
        /// </summary>
        public string NickName { get; set; }

        /// <summary>
        /// 帳號
        /// </summary>
        public string Account { get; set; }

        /// <summary>
        /// 角色
        /// </summary>
        public string Role { get; set; }

        /// <summary>
        /// 建立日期
        /// </summary>
        public DateTime Create { get; set; }

        /// <summary>
        /// 最後登入時間
        /// </summary>
        public DateTime? LastLoginTime { get; set; }

        /// <summary>
        /// 最後登入IP
        /// </summary>
        public string? LastLoginIp { get; set; }

        /// <summary>
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}
