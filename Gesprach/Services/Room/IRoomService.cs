using Gesprach.Common.ViewModels;

namespace Gesprach.Services.Room
{
    public interface IRoomService
    {
        Task<ResponseModel> PinRoomUpdate(int userId, int roomId, bool isPin);
    }
}
