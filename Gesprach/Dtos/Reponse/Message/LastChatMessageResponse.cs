using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.Dtos.Reponse.Message
{
    public class LastChatMessageResponse
    {
        public int RoomId { get; set; }
        public int? MessageId { get; set; }
        public int SenderId { get; set; }
        /// <summary>
        /// 未讀數
        /// </summary>
        public int Unread { get; set; }
        public DateTime Create { get; set; }
        public List<ContentType> Content { get; set; } = new();
        
    }
    public class ContentType
    {
        public string Type { get; set; }
        public string Text { get; set; }
        public List<MessageHistoryFile> Files { get; set; } = new();
    }
}
