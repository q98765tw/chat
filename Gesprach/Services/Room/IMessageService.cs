using Gesprach.Common.ViewModels;
using Gesprach.Dtos.Reponse.Message;

namespace Gesprach.Services.Room
{
    public interface IMessageService
    {
        Task<ResponseModel> SendMessageAsync(int userId, int roomId, string content);
        Task<ResponseModel> SendMessageAsync(int userId, int roomId, string fileName, string contentType, byte[] fileData);
        Task<ResponseDataModel<List<MessageHistoryResponse>>> SyncMessageHistoryAsync(int userId, int historyId);
        Task<ResponseModel> MessageAnchorAsync(int userId, int roomId, int messageId);
    }
}
