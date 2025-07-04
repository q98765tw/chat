namespace Gesprach.Common
{
    public static class AuthConstants
    {
        public static class Claim
        {
            /// <summary>
            /// 管理員 ID
            /// </summary>
            public const string AdminId = "AdminId";

            /// <summary>
            /// 角色 ID
            /// </summary>
            public const string RoleId = "RoleId";

            /// <summary>
            /// 角色
            /// </summary>
            public const string Role = "Role";

            /// <summary>
            /// 公司 ID
            /// </summary>
            public const string CustomerId = "CustomerId";

            /// <summary>
            /// 部門 ID
            /// </summary>
            public const string DeptId = "DeptId";

            /// <summary>
            /// 用戶 ID
            /// </summary>
            public const string UserId = "UserId";

            /// <summary>
            /// 用戶 登入GUID
            /// </summary>
            public const string UserGuid = "UserGuid";

            /// <summary>
            /// "web" or "app"
            /// </summary>
            public const string UserPlatform = "UserPlatform";
            /// <summary>
            /// 角色修改時間
            /// </summary>
            public const string RoleModifiedTime = "RoleModifiedTime";

            /// <summary>
            /// 權限
            /// </summary>
            public const string Permission = "Permission";

            /// <summary>
            /// 每次登入更新的識別碼
            /// </summary>
            public const string AdminGuid = "AdminGuid";
        }

        /// <summary>
        /// 權限代碼
        /// </summary>
        public static class Permission
        {
            /// <summary>
            /// 管理員帳號管理-檢視內容
            /// </summary>
            public const string ViewAdminAccount = "VIEW_ADMIN_ACCOUNT";

            /// <summary>
            /// 管理員帳號管理-新增編輯
            /// </summary>
            public const string EditAdminAccount = "EDIT_ADMIN_ACCOUNT";

            /// <summary>
            /// 管理員帳號管理-凍結解凍
            /// </summary>
            public const string ThawAdminAccount = "THAW_ADMIN_ACCOUNT";

            /// <summary>
            /// 用戶帳號管理-檢視內容
            /// </summary>
            public const string ViewUserAccount = "VIEW_USER_ACCOUNT";

            /// <summary>
            /// 用戶帳號管理-新增編輯
            /// </summary>
            public const string EditUserAccount = "EDIT_USER_ACCOUNT";

            /// <summary>
            /// 用戶帳號管理-凍結解凍
            /// </summary>
            public const string ThawUserAccount = "THAW_USER_ACCOUNT";

            /// <summary>
            /// 角色管理-檢視內容
            /// </summary>
            public const string ViewRole = "VIEW_ROLE";

            /// <summary>
            /// 角色管理-新增編輯
            /// </summary>
            public const string EditRole = "EDIT_ROLE";
        }

        public static class Constant 
        { 
            /// <summary>
            /// 好友人數上限
            /// </summary>
            public const int FriendMaxCount = 3000;
        }
    }
}
