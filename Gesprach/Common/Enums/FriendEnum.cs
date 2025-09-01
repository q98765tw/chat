namespace Gesprach.Common.Enums
{
    public class FriendEnum
    {
        public enum InviteFriendType 
        {
            pending = 0, // 等待中
            accepted = 1, // 已接受
            no_request = 2, // 已拒絕、尚未發送請求
        }
        public enum FriendStatus
        {
            Friend = 0, // 好友
            Deleted = 1, // 已刪除好友
            //BlockedByMe = 1, // 被封鎖
            //BlockedByThem = 2, // 封鎖別人
        }
        public enum FriendHistoryAction
        {
            Invite_friend_sent = 0,  //發出好友邀請
            Invite_friend_accepted = 1, //接受好友邀請
            Invite_friend_rejected = 2, //拒絕好友邀請
            Friend_added = 3, //添加好友
            Friend_removed = 4, //移除好友
            Blacklist_added = 5, //添加黑名單
            Blacklist_removed = 6, //移除黑名單
            Friend_Updated = 7, //更新個人資訊
        }
    }
}
