using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.Dtos.Reponse.Message
{
    public class MessageHistoryResponse
    {
        public int HistoryId { get; set; }
        public int UserId { get; set; }
        public int RoomId { get; set; }
        public int MessageId { get; set; }
        public int? ChatfileId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public DateTime Create { get; set; }
        public MessageHistoryAction Action { get; set; }
        public string Content { get; set; } = string.Empty;
    }
}
