using System.ComponentModel.DataAnnotations;

namespace Gesprach.Dtos.Request.Room
{
    public class DeleteRoomRequest
    {
        [Required]
        public int RoomId { get; set; }
    }
}
