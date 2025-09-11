using Gesprach.Common.Enums;
using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.WebSockets.WsModels.Message
{
    public class MessageSendEvent
    {
        public List<int> TargetUserIds { get; set; }
        public int RoomId { get; set; }
        public int UserId { get; set; }
        public int? MessageId { get; set; }
        public int? BundleMessageId { get; set; }
        /// <summary>
        /// 回覆的訊息 ID
        /// </summary>
        public int? ReplyMessageId { get; set; }
        public string? Content { get; set; }
        public string Uuid { get; set; }
        public DateTime Create { get; set; }
        public WebSocketTypeEnum MessageType { get; set; }
        public int? HistoryId { get; set; } // 新增歷程 ID
        public List<MessageFileDto> Files { get; set; } = new();
    }

    public class MessageFileDto
    {
        public int MessageId { get; set; } // 單檔案對應的 Message ID
        public string FileName { get; set; }
        public string FileUrl { get; set; }
        public MessageType Type { get; set; } // 圖片 / 影片
        public int? Order { get; set; } // 檔案順序
    }
}
