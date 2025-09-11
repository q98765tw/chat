using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.Dtos.Reponse.Message
{
    public class MessageHistoryResponse
    {
        public int HistoryId { get; set; }
        public int UserId { get; set; }
        public int RoomId { get; set; }
        public int? BundleMessageId { get; set; }
        public int? MessageId { get; set; }
        /// <summary>
        /// 要回覆的訊息 ID
        /// </summary>
        public int? ReplyMessageId { get; set; }
        public DateTime Create { get; set; }
        public MessageHistoryAction Action { get; set; }
        public string Content { get; set; } = string.Empty;
        /// <summary>
        /// 前端記錄鍵值
        /// </summary>
        public string Uuid { get; set; }
        public List<MessageHistoryFile> Files { get; set; } = new();
    }

    public class MessageHistoryFile
    {
        public int ChatfileId { get; set; }
        public int MessageId { get; set; }
        public string FileName { get; set; }
        public string FileUrl { get; set; }
        public int? Order { get; set; } // 檔案順序
    }
}
