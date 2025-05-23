using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class Permission : BaseEntity
    {
        public Permission()
        {
            RolePermissions = new HashSet<RolePermission>();
        }

        /// <summary>
        /// 名稱
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string Description { get; set; }

        public virtual ICollection<RolePermission> RolePermissions { get; set; }
    }
}
