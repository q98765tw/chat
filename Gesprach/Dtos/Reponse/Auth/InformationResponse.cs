namespace Gesprach.Dtos.Reponse.Auth
{
    public class InformationResponse
    {
        /// <summary>
        /// 帳號
        /// </summary>
        public string Account { get; set; }

        /// <summary>
        /// 暱稱
        /// </summary>
        public string NickName { get; set; }

        /// <summary>
        /// 頭貼路徑
        /// </summary>
        public string? ImageUrl { get; set; }

        /// <summary>
        /// 權限角色名稱
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// 權限代碼陣列
        /// </summary>
        public List<string> Permissions { get; set; }

        /// <summary>
        /// 目前 IP 位址
        /// </summary>
        public string IpAddress { get; set; }

        /// <summary>
        /// 是否綁定google驗證器
        /// </summary>
        public bool IsGoogleAuthEnabled { get; set; }

        /// <summary>
        /// 地址（城市、國家）
        /// </summary>
        public string? Location { get; set; }
    }
}
