using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class Role : BaseAuditableEntity
    {
        /// <summary>
        /// 角色
        /// </summary>
        public Role()
        {
            Admins = new HashSet<Admin>();
            RolePermissions = new HashSet<RolePermission>();
        }

        /// <summary>
        /// 名稱
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 操作人
        /// </summary>
        public string ModifiedBy { get; set; }

        public virtual ICollection<Admin> Admins { get; set; }

        public virtual ICollection<RolePermission> RolePermissions { get; set; }
    }
}
