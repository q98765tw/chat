namespace Gesprach.Dtos.Reponse.Auth
{
    public class FailedAttemptResponse
    {
        /// <summary>
        /// 驗證錯誤次數
        /// </summary>
        public int? FailedAttempts { get; set; }
    }
}
