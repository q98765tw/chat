namespace Gesprach.Common.ViewModels
{
    public enum ResponseCode
    {
        /// <summary>
        /// 成功
        /// </summary>
        SUCCESS = 1,

        /// <summary>
        /// 確認刪除，目前使用該角色的帳號將切換為預設角色
        /// </summary>
        ROLE_REMOVED_WITH_ACCOUNT_TRANSFER = 1000,

        /// <summary>
        /// 非法參數
        /// </summary>
        BAD_PARAMS = -1,

        /// <summary>
        /// 系統錯誤
        /// </summary>
        ERROR = -2,

        /// <summary>
        /// 失敗
        /// </summary>
        FAIL = -3,

        /// <summary>
        /// 未登入
        /// </summary>
        NO_LOGIN = -4,

        /// <summary>
        /// 無權限
        /// </summary>
        FORBID = -5,

        /// <summary>
        /// Token 過期
        /// </summary>
        TOKEN_EXPIRED = -6,

        /// <summary>
        /// 無效 Token
        /// </summary>
        TOKEN_INVALID = -7,

        /// <summary>
        /// 異常請求
        /// </summary>
        BAD_REQUEST = -8,

        /// <summary>
        /// 需求不存在
        /// </summary>
        REQUEST_NOT_FOUND = -9,


        // Auth

        /// <summary>
        /// 系統管理員不可異動
        /// </summary>
        ADMINISTRATOR_CANNOT_EDIT = -1000,

        /// <summary>
        /// 帳號不存在
        /// </summary>
        ACCOUNT_NOT_FOUND = -1001,

        /// <summary>
        /// 密碼錯誤
        /// </summary>
        PASSWORD_ERROR = -1002,

        /// <summary>
        /// 帳號已停用
        /// </summary>
        ACCOUNT_BANNED = -1003,

        /// <summary>
        /// 管理員不存在
        /// </summary>
        ADMIN_NOT_FOUND = -1004,

        /// <summary>
        /// 帳號已存在
        /// </summary>
        ACCOUNT_EXIST = -1005,

        /// <summary>
        /// 密碼確認不符合
        /// </summary>
        PASSWORD_NOT_MATCH = -1006,

        /// <summary>
        /// 角色不存在
        /// </summary>
        ROLE_NOT_FOUND = -1007,

        /// <summary>
        /// 角色名稱已存在
        /// </summary>
        ROLE_NAME_EXIST = -1008,

        /// <summary>
        /// 未匹配實際權限
        /// </summary>
        PERMISSION_NOT_MATCH = -1009,

        /// <summary>
        /// 角色使用中
        /// </summary>
        ROLE_IN_USE = -1010,

        /// <summary>
        /// 權限異動
        /// </summary>
        PERMISSION_IS_MODIFIED = -1011,

        /// <summary>
        /// 帳戶GUID不與最新GUID匹配
        /// </summary>
        ADMINGUID_MISMATCH = -1012,

        /// <summary>
        /// 需要提供驗證碼
        /// </summary>
        OTP_REQUIRED = -1013,

        /// <summary>
        /// 驗證碼錯誤
        /// </summary>
        OTP_INVALID = -1014,

        /// <summary>
        /// 尚未建立 Google Auth
        /// </summary>
        NOT_INITIALIZED = -1015,

        /// <summary>
        /// 尚未綁定
        /// </summary>
        NOT_BOUND = -1016,

        /// <summary>
        /// 密碼為白癡組合或與帳號相同
        /// </summary>
        PASSWORD_TOO_SIMPLE = -1017,

        //User Login Guid

        /// <summary>
        /// 無效的登入平台
        /// </summary>
        INVALID_PLATFORM = -2001,

        /// <summary>
        /// Login Guid不存在
        /// </summary>
        GUID_NOT_FOUND = -2004,

        /// <summary>
        /// 舊登入者的GUID和新的不同
        /// </summary>
        GUID_NOT_MATCH = -2005,

        //Backpage 後台

        /// <summary>
        /// 用戶不存在
        /// </summary>
        USER_NOT_FOUND = -3006,

        /// <summary>
        /// 不是用戶系統管理員
        /// </summary>
        NOT_USER_ADMIN = -3007,

        /// <summary>
        /// 和舊密碼不符合
        /// </summary>
        OLD_PASSWORD_MISMATCH = -3008,

        /// <summary>
        /// 產品不存在
        /// </summary>
        PRODUCT_NOT_FOUND = -3009,

        /// <summary>
        /// 當前無法使用此Type
        /// </summary>
        TYPE_DISABLE = -3010,

        // file

        /// <summary>
        /// 檔案上傳失敗
        /// </summary>
        FILE_UPLOAD_FAIL = -4001,

        /// <summary>
        /// 檔案大小超過限制
        /// </summary>
        FILE_SIZE_ERROR = -4002,

        /// <summary>
        /// 檔案格式錯誤
        /// </summary>
        FILE_FORMAT_ERROR = -4003,

        /// <summary>
        /// 檔案比例不正確
        /// </summary>
        FILE_ASPECT_RATIO_ERROR = -4004,

        //上傳檔案相關

        /// <summary>
        /// 上傳檔案無檔名，請提供有效的圖片檔案。
        /// </summary>
        FILE_NO_NAME = -4005,

        /// <summary>
        /// 上傳檔案超過4MB限制
        /// </summary>
        FILE_SIZE_EXCEEDED = -4006,

        /// <summary>
        /// 檔案格式不符合
        /// </summary>
        FILE_FORMAT_NOT_ALLOWED = -4007,

        // 好友、黑名單相關

        /// <summary>
        /// 好友已存在
        /// </summary>
        FRIEND_EXIST = -5001,

        /// <summary>
        /// 好友不存在
        /// </summary>
        FRIEND_NOT_FOUND = -5002,
        /// <summary>
        /// 好友達上限
        /// </summary>
        FRIEND_MAX_COUNT = -5003,

        /// <summary>
        /// 黑名單不存在
        /// </summary>
        BLACKLIST_NOT_FOUND = -5004,

        /// <summary>
        /// 訊息不存在
        /// </summary>
        MESSAGE_NOT_FOUND = -6001,

        /// <summary>
        /// 房間不存在
        /// </summary>
        ROOM_NOT_FOUND = -6002,

        /// <summary>
        /// 只能撤回自己的訊息
        /// </summary>
        UNAUTHORIZED = -6003,
    }
}
