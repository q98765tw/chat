using Gesprach.Common.Enums;
using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.WebSockets.WsModels
{
    public class MessageSendEvent
    {
        public List<int> TargetUserIds { get; set; }
        public int RoomId { get; set; }
        public int? BundleMessageId { get; set; }
        public string? Content { get; set; }
        public DateTime Create { get; set; }
        public WebSocketTypeEnum MessageType { get; set; }
        public List<MessageFileDto> Files { get; set; }
    }

    public class MessageFileDto
    {
        public int MessageId { get; set; } // 單檔案對應的 Message ID
        public string FileName { get; set; }
        public string FileUrl { get; set; }
        public MessageType Type { get; set; } // 圖片 / 影片
    }
}
