using Gesprach.Common.ViewModels;
using Gesprach.Dtos.Reponse.Message;

namespace Gesprach.Services.Room
{
    public interface IMessageService
    {
        Task<ResponseModel?> SendMessageAsync(int userId, int roomId, string content, string uuid, int? replyMessageId = null);
        Task<ResponseModel> SendBundleMessageAsync(int userId, int roomId, string? remark, List<(string FileName, string ContentType, byte[] FileData)> files, string uuid, int? replyMessageId = null);
        Task<ResponseDataModel<List<MessageHistoryResponse>>> SyncMessageHistoryAsync(int userId, int historyId);
        Task<ResponseModel?> MessageAnchorAsync(int userId, int roomId, int messageId);
        Task<ResponseDataModel<List<LastChatMessageResponse>>> GetLastMessagesAsync(int userId);
        Task<ResponseDataModel<List<MessageHistoryResponse>>> GetRoomMessageHistoryAsync(int userId, int roomId, int historyId);
        Task<ResponseModel?> SetPinnedMessageAsync(int userId, int roomId, int messageId, bool isPinned);
        Task<ResponseModel?> SendPinnedAnnouncementAsync(int userId, int roomId, int pinMessageId, string uuid, string content = "");
        Task<ResponseDataModel<List<PinnedMessageResponse>>> GetPinnedMessagesAsync(int userId, int roomId);
        Task<ResponseDataModel<List<RoomMemberReadStatusDto>>> GetRoomMemberReadStatusAsync(int userId, int roomId);
        Task<ResponseDataModel<List<ChatRoomBaseStateResponse>>> GetChatRoomBaseStateAsync(int userId);
        Task<ResponseModel?> WithdrawMessageAsync(int userId, int messageId);
        Task<ResponseModel?> DeleteMessageAsync(int userId, int messageId);
        Task<ResponseModel?> HideRoomForUserAsync(int userId, int roomId);
    }
}
