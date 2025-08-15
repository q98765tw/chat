namespace Gesprach.Dtos.Reponse.Message
{
    public class LastChatMessageResponse
    {
        public int RoomId { get; set; }
        public int HistoryId { get; set; }
        public int? MessageId { get; set; }
        public int UserId { get; set; }
        public string Content { get; set; }
        public List<MessageHistoryFile> Files { get; set; } = new();
        public DateTime Create { get; set; }
    }
}
