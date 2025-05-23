namespace Gesprach.Dtos.Reponse.Auth
{
    public class LoginResponse
    {
        /// <summary>
        /// 登入驗證錯誤次數
        /// </summary>
        public int? LoginFailedAttempts { get; set; }

        /// <summary>
        /// Json Web Token
        /// </summary>
        public string Token { get; set; }
    }
}
