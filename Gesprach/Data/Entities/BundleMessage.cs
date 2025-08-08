using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class BundleMessage : BaseAuditableEntity
    {
        /// <summary>
        /// 這捆訊息的備註
        /// </summary>
        public string? MessageRemark { get; set; }

        public virtual ICollection<Message> Messages { get; set; }
        public virtual ICollection<MessageHistory> MessageHistories { get; set; }
    }
}
