using Gesprach.Common;
using Gesprach.Common.Enums;
using System.ComponentModel.DataAnnotations;

namespace Gesprach.Dtos.Request.Auth
{
    public class UpdateUserRequest
    {
        /// <summary>
        /// 用戶ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 頭貼URL
        /// </summary>
        public string? Avatar { get; set; } = null;
        /// <summary>
        /// 暱稱
        /// </summary>
        [Required]
        [RegularExpression(Regexp.NickNamePattern)]
        public string NickName { get; set; }

        /// <summary>
        /// 密碼
        /// </summary>
        [Required]
        [RegularExpression(Regexp.PasswordPattern)]
        public string Password { get; set; }

        /// <summary>
        /// 確認密碼
        /// </summary>
        [Required]
        [Compare("Password", ErrorMessage = "密碼與確認密碼不一致")]
        public string ConfirmPassword { get; set; }

        /// <summary>
        /// 性別
        /// </summary>
        [Required]
        [EnumDataType(typeof(Gender))]
        public Gender Gender { get; set; }

        /// <summary>
        /// 國碼
        /// </summary>
        [EnumDataType(typeof(CountryCode))]
        public CountryCode? CountryCode { get; set; }

        /// <summary>
        /// 電話號碼
        /// </summary>
        public string? PhoneNumber { get; set; }

        /// <summary>
        /// 備註
        /// </summary>
        public string? Note { get; set; } = null;
    }
}
