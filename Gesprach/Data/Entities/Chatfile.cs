using Gesprach.Common;

namespace Gesprach.Data.Entities
{
    public class Chatfile : BaseAuditableEntity
    {
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;

    }
}
