using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Persistence;
using Gesprach.Services.Utility;
using Gesprach.WebSockets.EventHandler;
using Microsoft.EntityFrameworkCore;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Gesprach.Services.Room
{
    public class RoomService : IRoomService
    {
        private readonly RealtimeEventHandler _handler;
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<RoomService> _logger;
        public RoomService(
            RealtimeEventHandler handler,
            GesprachDbContext dbContext,
            ILogger<RoomService> logger)
        {
            _handler = handler;
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<ResponseModel> PinRoomUpdate(int userId, int roomId, bool isPin)
        {
            var roomMember = await _dbContext.RoomMembers
        .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);

            if (roomMember == null)
            {
                return new ResponseModel(ResponseCode.USER_NOT_FOUND, "使用者不在該聊天室內");
            }

            if (isPin)
            {
                // 設定釘選時間
                roomMember.PinTime = DateTime.UtcNow;
            }
            else
            {
                // 取消釘選
                roomMember.PinTime = null;
            }

            _dbContext.RoomMembers.Update(roomMember);
            await _dbContext.SaveChangesAsync();

            // WebSocket 回傳通知，只發給自己
            await _handler.SendToUserAsync(userId, new
            {
                roomId = roomId,
                isPin = isPin,
                pinTime = roomMember.PinTime
            }, $"{userId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", WebSocketTypeEnum.Room_Pin_Updated);


            return new ResponseModel(ResponseCode.SUCCESS);
        }
    }
}
