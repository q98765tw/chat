using Gesprach.Common;
using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.Data.Entities
{
    public class Message : BaseAuditableEntity
    {
        public int RoomId { get; set; }
        public int? UserId { get; set; }
        /// <summary>
        /// 回覆訊息的Id
        /// </summary>
        public int? ReplyMessageId { get; set; }
        /// <summary>
        /// 訊息格式
        /// </summary>
        public MessageType Type { get; set; }
        /// <summary>
        /// 訊息狀態
        /// </summary>
        public MessageState State { get; set; }
        public string Content { get; set; }
        public virtual User User { get; set; }
        public virtual Message ReplyMessage { get; set; }
        public virtual Room Room { get; set; }

        public virtual ICollection<Message> InverseReplyMessage { get; set; }

    }
}
