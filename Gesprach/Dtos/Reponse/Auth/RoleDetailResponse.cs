namespace Gesprach.Dtos.Reponse.Auth
{
    public class RoleDetailResponse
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
        /// 權限代碼陣列
        /// </summary>
        public List<string> Permissions { get; set; }
    }
}
