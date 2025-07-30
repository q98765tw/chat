using Gesprach.Common.Enums;

namespace Gesprach.Dtos.Reponse.User
{
    public class UserInformationResponse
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
        /// 備註
        /// </summary>
        public string? Note { get; set; }

        /// <summary>
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}
