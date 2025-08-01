namespace Gesprach.Dtos.Reponse.User
{
    public class UserBasicInformationResponse
    {
        /// <summary>
        /// 使用者id
        /// </summary>
        public int userId { get; set; }

        /// <summary>
        /// 頭像
        /// </summary>
        public string Avatar { get; set; }

        /// <summary>
        /// 帳號
        /// </summary>
        public string Account { get; set; }

        /// <summary>
        /// 暱稱
        /// </summary>
        public string? NickName { get; set; }

        /// <summary>
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}
