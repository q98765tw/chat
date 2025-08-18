using Gesprach.Common.ViewModels;
using Gesprach.Dtos.Reponse.Contact;

namespace Gesprach.Services.Contacts
{
    public interface IContactService
    {
        Task<ResponseDataModel<List<ConactHistoryResponse>>> SyncConactHistoryAsync(int userId, int historyId);
        Task<ResponseDataModel<SearchAccountResponse>> SearchAccountAsync(int userId, string account, string phone);
        Task<ResponseModel> SendFriendRequestAsync(int senderId, int receiverId);
        Task<ResponseModel> AcceptFriendRequestAsync(int receiverUserId, int senderUserId);
        Task<ResponseModel> RejectFriendRequestAsync(int receiverUserId, int senderUserId);
        Task<ResponseModel> RemoveFriendAsync(int userIdA, int userIdB);
        Task<ResponseModel> AddBlacklistAsync(int userId, int blackUserId);
        Task<ResponseModel> RemoveBlacklistAsync(int userId, List<int> blackUserId);
    }

}
