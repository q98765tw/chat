using Gesprach.Common;
using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.Data.Entities
{
    public class Message : BaseAuditableEntity
    {
        public int RoomId { get; set; }
        public int UserId { get; set; }
        public int? BundleMessageId { get; set; } = null;
        /// <summary>
        /// 回覆訊息的Id
        /// </summary>
        public int? ReplyMessageId { get; set; }
        public int? PinMessageId { get; set; } = null;
        /// <summary>
        /// 聊天檔案Id
        /// </summary>
        public int? ChatfileId { get; set; } = null;
        /// <summary>
        /// 訊息格式
        /// </summary>
        public MessageType Type { get; set; }
        /// <summary>
        /// 訊息狀態
        /// </summary>
        public MessageState State { get; set; }
        public string Content { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        /// <summary>
        /// 一綑訊息的順序
        /// </summary>
        public int? OrderIndex { get; set; } = null;
        /// <summary>
        /// 前端記錄鍵值
        /// </summary>
        public string Uuid { get; set; }

        public virtual User User { get; set; }
        public virtual Message ReplyMessage { get; set; }
        public virtual Message PinMessage { get; set; }
        public virtual Room Room { get; set; }
        public virtual BundleMessage BundleMessage { get; set; }
        public virtual Chatfile Chatfile { get; set; }
        public virtual ICollection<Message> InverseReplyMessage { get; set; }
        public virtual ICollection<Message> InversePinnedMessage { get; set; }
        public virtual ICollection<PinnedMessage> PinnedMessages { get; set; }

    }
}
