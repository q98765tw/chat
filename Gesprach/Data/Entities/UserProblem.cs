using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class UserProblem : BaseAuditableEntity
    {
        /// <summary>
        /// 問題圖片1
        /// </summary>
        public string? ProblemImage1 { get; set; }

        /// <summary>
        /// 問題圖片2
        /// </summary>
        public string? ProblemImage2 { get; set; }

        /// <summary>
        /// 問題圖片3
        /// </summary>
        public string? ProblemImage3 { get; set; }

        /// <summary>
        /// 問題描述
        /// </summary>
        public string ProblemDescribe { get; set; }

        /// <summary>
        /// 聯絡方式
        /// </summary>
        public string Contact { get; set; }
    }
}
