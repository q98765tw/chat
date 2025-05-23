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
            /// 帳號管理-檢視
            /// </summary>
            public const string ViewAccount = "VIEW_ACCOUNT";

            /// <summary>
            /// 帳號管理-操作
            /// </summary>
            public const string EditAccount = "EDIT_ACCOUNT";

            /// <summary>
            /// 客戶資料管理-檢視
            /// </summary>
            public const string ViewCustomer = "VIEW_CUSTOMER";

            /// <summary>
            /// 客戶資料管理-操作
            /// </summary>
            public const string EditCustomer = "EDIT_CUSTOMER";

            /// <summary>
            /// 客戶庫存管理-檢視
            /// </summary>
            public const string ViewInventory = "VIEW_INVENTORY";

            /// <summary>
            /// 客戶庫存管理-操作
            /// </summary>
            public const string EditInventory = "EDIT_INVENTORY";

            /// <summary>
            /// 客戶出貨管理-檢視
            /// </summary>
            public const string ViewShipment = "VIEW_SHIPMENT";

            /// <summary>
            /// 客戶出貨管理-操作
            /// </summary>
            public const string EditShipment = "EDIT_SHIPMENT";

            /// <summary>
            /// 權限管理 檢視
            /// </summary>
            public const string ViewPermission = "VIEW_PERMISSION";

            /// <summary>
            /// 權限管理 操作
            /// </summary>
            public const string EditPermission = "EDIT_PERMISSION";

            /// <summary>
            /// 系統維護 檢視
            /// </summary>
            public const string ViewSystem = "VIEW_SYSTEM";

            /// <summary>
            /// 系統維護 操作
            /// </summary>
            public const string EditSystem = "EDIT_SYSTEM";
        }
    }
}
