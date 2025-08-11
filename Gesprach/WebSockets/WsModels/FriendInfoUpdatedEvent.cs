namespace Gesprach.WebSockets.WsModels
{
    public class FriendInfoUpdatedEvent
    {
        public List<int> TargetUserIds { get; set; } = new(); // 接收者好友 ID
        public int UserId { get; set; } // 更新者 ID
        public string Avatar { get; set; } // 新頭貼 URL
        public string Nickname { get; set; } // 暱稱變更
        public DateTime UpdateTime { get; set; }
    }
}
