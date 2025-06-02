using System.Text.RegularExpressions;

namespace Gesprach.Common
{
    public static partial class Regexp
    {
        // -------------------------- 權限管理 --------------------------

        // lang=regex
        /// <summary>
        /// 帳號
        /// <para>最少4位數最多20位數，僅限輸入半形英文和數字，符號僅允許「.」和「_」</para>
        /// <para>帳號需為半形英數字做為開頭或結束</para>
        /// </summary>
        public const string AdminAccountPattern = @"^[a-zA-Z0-9][a-zA-Z0-9._]{2,18}[a-zA-Z0-9]$";

        [GeneratedRegex(AdminAccountPattern)]
        public static partial Regex AdminAccount();

        // lang=regex
        /// <summary>
        /// 密碼
        /// <para>最少6位數最高20位數，僅限輸入半形英數字或半形符號</para>
        /// </summary>
        public const string PasswordPattern = @"^[a-zA-Z0-9!“”""#$%&'()*+,./:;<=>?@\\^_`{|}~-]{6,20}$";

        [GeneratedRegex(PasswordPattern)]
        public static partial Regex Password();

        // lang=regex
        /// <summary>
        /// Google Auth 驗證碼
        /// </summary>
        public const string GoogleAuthPattern = @"^\d{6,6}$";

        // lang=regex
        /// <summary>
        /// 暱稱
        /// <para>最少1位數最高10位數,僅限輸入中文、半形英數字或半形符號</para>
        /// </summary>
        public const string AdminNickNamePattern = @"^[\u4e00-\u9fffa-zA-Z0-9!“”""#$%&'()*+,./:;<=>?@\\^_`{|}~-]{1,10}$";

        [GeneratedRegex(AdminNickNamePattern)]
        public static partial Regex AdminNickName();

        // lang=regex
        /// <summary>
        /// 暱稱
        /// <para>最少1位數最高16位數,僅限輸入中文、半形英數字或半形符號</para>
        /// </summary>
        public const string NickNamePattern = @"^[\u4e00-\u9fffa-zA-Z0-9!“”""#$%&'()*+,./:;<=>?@\\^_`{|}~-]{1,16}$";

        [GeneratedRegex(NickNamePattern)]
        public static partial Regex NickName();

        // lang=regex
        /// <summary>
        /// 角色名稱
        /// <para>最少1位數最高10位數,僅限輸入中文、半形英數字</para>
        /// </summary>
        public const string RoleNamePattern = @"^[\u4e00-\u9fffa-zA-Z0-9]{1,10}$";

        [GeneratedRegex(RoleNamePattern)]
        public static partial Regex RoleName();

        // lang=regex
        /// <summary>
        /// 權限代碼
        /// </summary>
        public const string PermissionCodePattern = @"^[A-Z_]+$";

        [GeneratedRegex(PermissionCodePattern)]
        public static partial Regex PermissionCode();
    }
}
