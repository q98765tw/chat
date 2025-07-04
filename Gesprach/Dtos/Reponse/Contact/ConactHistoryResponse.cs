using static Gesprach.Common.Enums.FriendEnum;

namespace Gesprach.Dtos.Reponse.Contact
{
    public class ConactHistoryResponse
    {
        public int UserId { get; set; }
        public int TargetUserId { get; set; }
        public FriendHistoryAction Action { get; set; }
    }
}
