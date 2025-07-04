using static Gesprach.Common.Enums.FriendEnum;

namespace Gesprach.Dtos.Reponse.Contact
{
    public class SearchAccountResponse
    {
        public int UserId { get; set; }
        public string Avatar { get; set; } = string.Empty;
        public string NickName { get; set; } = string.Empty;
        public string Account { get; set; } = string.Empty;
        public InviteFriendType InviteFriendType { get; set; } 
    }
}
