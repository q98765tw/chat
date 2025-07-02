namespace Gesprach.Common.Enums
{
    public class FriendEnum
    {
        public enum InviteFriendType 
        { 
            pending = 0, // 等待中
            accepted = 1, // 已接受
            rejected = 2, // 已拒絕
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
            invite_sent = 0,  //發出好友邀請
            invite_accepted = 1, //接受好友邀請
            invite_rejected = 2, //拒絕好友邀請
            friend_added = 3, //添加好友
            friend_removed = 4, //移除好友
        }
    }
}
