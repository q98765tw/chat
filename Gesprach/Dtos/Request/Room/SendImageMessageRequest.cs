using System.ComponentModel.DataAnnotations;

namespace Gesprach.Dtos.Request.Room
{
    public class SendImageMessageRequest
    {
        [Required]
        public int RoomId { get; set; }
        /// <summary>
        /// 要回覆的訊息 ID
        /// </summary>
        public int? ReplyMessageId { get; set; }

        /// <summary>最多 10 個圖片或影片檔案</summary>
        [Required]
        [MaxLength(10)]
        public List<IFormFile> Files { get; set; }

        /// <summary>可選備註文字</summary>
        public string? Remark { get; set; }
        public string Uuid { get; set; }
    }

}
