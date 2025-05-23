namespace Gesprach.Common
{
    public abstract class BaseAuditableEntity : BaseEntity
    {
        protected BaseAuditableEntity()
        {
            Create = DateTimeHelper.PrunedUtcNow();
        }

        /// <summary>
        /// 建立時間
        /// </summary>
        public DateTime Create { get; set; }

        /// <summary>
        /// 最後修改時間
        /// </summary>
        public DateTime? LastModified { get; set; }

        public void SetLastModified()
        {
            LastModified = DateTimeHelper.PrunedUtcNow();
        }
    }
}
