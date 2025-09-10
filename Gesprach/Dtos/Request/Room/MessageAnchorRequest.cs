using System.ComponentModel.DataAnnotations;

namespace Gesprach.Dtos.Request.Room
{
    public class MessageAnchorRequest
    {
        [Required]
        public int RoomId { get; set; }
        [Required]
        public int MessageId { get; set; }
    }
}
