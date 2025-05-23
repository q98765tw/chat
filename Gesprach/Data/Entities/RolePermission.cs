using Gesprach.Common;
using static Gesprach.Common.AuthConstants;

namespace Gesprach.Data.Entities
{
    /// <summary>
    /// 角色權限
    /// </summary>
    public class RolePermission : BaseAuditableEntity
    {
        /// <summary>
        /// 角色 ID
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// 權限 ID
        /// </summary>
        public int PermissionId { get; set; }

        public virtual Role Role { get; set; }
        public virtual Permission Permission { get; set; }
    }
}
