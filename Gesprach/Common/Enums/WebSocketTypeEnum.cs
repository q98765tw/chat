namespace Gesprach.Common.Enums
{
    public enum WebSocketTypeEnum
    {
        // 心跳包
        ping = 0,
        // 心跳回應包
        pong = 1, 
        /// <summary>
        /// 搜尋帳號
        /// </summary>
        Search_Account = 2,
        /// <summary>
        /// 發出好友邀請
        /// </summary>
        Invite_friend_sent = 3,
        /// <summary>
        /// 接受好友邀請
        /// </summary>
        Invite_friend_accepted = 4,
        /// <summary>
        /// 拒絕好友邀請
        /// </summary>
        Invite_friend_rejected = 5,
        /// <summary>
        /// 移除好友
        /// </summary>
        Friend_removed = 6,
        /// <summary>
        /// 添加黑名單
        /// </summary>
        Blacklist_added = 7,
        /// <summary>
        /// 移除黑名單
        /// </summary>
        Blacklist_removed = 8,
        /// <summary>
        /// 同步通訊錄
        /// </summary>
        SyncConactHistory = 9,
        /// <summary>
        /// 同步聊天歷史紀錄
        /// </summary>
        SyncMessageHistory = 10,
        /// <summary>
        /// 發送聊天訊息_文字
        /// </summary>
        Message_Added_Text = 11,
        /// <summary>
        /// 發送聊天訊息_檔案
        /// </summary>
        Message_Added_File = 12,
        /// <summary>
        /// 已讀錨點
        /// </summary>
        Message_Reed_Anchor = 13,
        /// <summary>
        /// 最後一筆聊天訊息
        /// </summary>
        Message_Last_Chat = 14,
        /// <summary>
        /// 釘選聊天室更新
        /// </summary>
        Room_Pin_Updated = 15,
        /// <summary>
        /// 單一聊天室歷史紀錄
        /// </summary>
        Single_MessageHistory = 16,
        /// <summary>
        /// 訊息置頂
        /// </summary>
        Message_Pinned = 17,
        /// <summary>
        /// 聊天室狀態
        /// </summary>
        SyncChatRoomBaseState = 18,
        /// <summary>
        /// 房間號碼創建
        /// </summary>
        PersonalChatRoomCreate = 19,
        /// <summary>
        /// 撤回訊息
        /// </summary>
        Message_Withdrawn = 20,
        /// <summary>
        /// 刪除訊息
        /// </summary>
        Message_Deleted = 21,
        /// <summary>
        /// 刪除聊天室訊息
        /// </summary>
        DeleteRoomMessages = 22,
        /// <summary>
        /// 置頂訊息公告
        /// </summary>
        PinMessage_Announcement = 23,
        /// <summary>
        /// 新好友邀請
        /// </summary>
        Friend_invite_received = 101,
        /// <summary>
        /// 好友邀請同意
        /// </summary>
        Friend_invite_accepted = 102,
        /// <summary>
        /// 好友個人資訊更新
        /// </summary>
        Friend_Info_Updated = 103,
        /// <summary>
        /// 被踢出連線
        /// </summary>
        Connection_Kicked = 104,
        /// <summary>
        /// 未讀數更新
        /// </summary>
        Unread_Count_Changed = 200
    }
}
