using Gesprach.Common.ViewModels;
using Gesprach.Dtos.Reponse.Room;

namespace Gesprach.Services.Room
{
    public interface IRoomService
    {
        Task<ResponseModel> PinRoomUpdate(int userId, int roomId, bool isPin);
        Task<ResponseDataModel<PrivateRoomIdResponse>> GetPrivateRoomIdAsync(int userId, int otherUserId);
    }
}
