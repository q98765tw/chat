using Gesprach.Common.Enums;

namespace Gesprach.Dtos.Reponse.Auth
{
    public class UserPageItemResponse
    {
        /// <summary>
        /// User ID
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
        /// 好友數量
        /// </summary>
        public int FriendNumber { get; set; }

        /// <summary>
        /// 性別
        /// </summary>
        public Gender Gender { get; set; }

        /// <summary>
        /// 國號
        /// </summary>
        public CountryCode? CountryCode { get; set; }

        /// <summary>
        /// 手機號碼
        /// </summary>
        public string? PhoneNumber { get; set; }

        /// <summary>
        /// 建立日期
        /// </summary>
        public DateTime Create { get; set; }

        /// <summary>
        /// 最後修改時間
        /// </summary>
        public DateTime? LastModified { get; set; }

        /// <summary>
        /// 啟用/停用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}
