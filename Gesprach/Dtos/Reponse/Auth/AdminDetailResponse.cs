namespace Gesprach.Dtos.Reponse.Auth
{
    public class AdminDetailResponse
    {
        /// <summary>
        /// Admin Id
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 頭貼路徑
        /// </summary>
        public string? ImageUrl { get; set; }

        /// <summary>
        /// 暱稱
        /// </summary>
        public string NickName { get; set; }

        /// <summary>
        /// 帳號
        /// </summary>
        public string Account { get; set; }

        /// <summary>
        /// 角色 Id
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// 狀態 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 備註
        /// </summary>
        public string? Remark { get; set; }
    }
}
