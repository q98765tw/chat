namespace Gesprach.Dtos.Reponse.Message
{
    public class PinnedMessageDto
    {
        public int MessageId { get; set; }
        /// <summary>
        /// 訊息內容
        /// </summary>
        public string Content { get; set; }
        /// <summary>
        /// 檔案連結
        /// </summary>
        public string FileUrl { get; set; }
        /// <summary>
        /// 發訊息的人
        /// </summary>
        public int UserId { get; set; }
        /// <summary>
        /// 訊息時間
        /// </summary>
        public DateTime MessageCreatedAt { get; set; }
        /// <summary>
        /// 置頂的人
        /// </summary>
        public int PinnedByUserId { get; set; }
        /// <summary>
        /// 置頂的人的名字
        /// </summary>
        public string PinnedByUserName { get; set; }
        public DateTime? PinTime { get; set; }
    }
}
