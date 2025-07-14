using Gesprach.Common.ViewModels;
using Gesprach.Dtos.Reponse.Message;

namespace Gesprach.Services.Room
{
    public interface IMessageService
    {
        Task<ResponseModel> SendMessageAsync(int userId, int roomId, string content);
        Task<ResponseDataModel<List<MessageHistoryResponse>>> SyncMessageHistoryAsync(int userId, int historyId);
    }
}
