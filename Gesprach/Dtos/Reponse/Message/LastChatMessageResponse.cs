namespace Gesprach.Dtos.Reponse.Message
{
    public class LastChatMessageResponse
    {
        public int RoomId { get; set; }
        public int HistoryId { get; set; }
        public int? MessageId { get; set; }
        public int UserId { get; set; }
        public string Content { get; set; }
        /// <summary>
        /// 未讀數
        /// </summary>
        public int Unread { get; set; }
        /// <summary>
        /// 成員數
        /// </summary>
        public int MemberCount { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string RoomAvatar { get; set; } = string.Empty;
        /// <summary>
        /// 釘選時間
        /// </summary>
        public DateTime? PinTime { get; set; }
        public List<MessageHistoryFile> Files { get; set; } = new();
        public DateTime Create { get; set; }
    }
}
