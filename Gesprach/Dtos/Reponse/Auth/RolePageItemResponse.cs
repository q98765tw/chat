namespace Gesprach.Dtos.Reponse.Auth
{
    public class RolePageItemResponse
    {
        /// <summary>
        /// 角色ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 角色名稱
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 操作人
        /// </summary>
        public string ModifiedBy { get; set; }

        /// <summary>
        /// 日期
        /// </summary>
        public DateTime Create { get; set; }
    }
}
