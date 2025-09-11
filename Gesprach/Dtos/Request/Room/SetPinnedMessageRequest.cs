using System.ComponentModel.DataAnnotations;

namespace Gesprach.Dtos.Request.Room
{
    public class SetPinnedMessageRequest
    {
        [Required]
        public int RoomId { get; set; }
        [Required]
        public int MessageId { get; set; }
        public bool IsPinned { get; set; }
    }
}
