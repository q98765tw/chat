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
    }
}
