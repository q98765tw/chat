using static Gesprach.Common.Enums.RoomEnum;

namespace Gesprach.Dtos.Reponse.Message
{
    public class ChatRoomBaseStateResponse
    {
        public int RoomId { get; set; }
        public RoomType Type { get; set; } // 0 -> 1對1 / 1 -> 群組
        public DateTime? PinTime { get; set; }
        public string? RoomName { get; set; } // 群聊才給
        public string? AvatarUrl { get; set; } // 群聊才給
        public int? AnchorMessageId { get; set; }
        public int Unread { get; set; }
        /// <summary>
        /// 朋友id
        /// </summary>
        public int? Uid { get; set; } // 1對1才給
    }
}
