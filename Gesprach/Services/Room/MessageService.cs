using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Message;
using Gesprach.Services.Contacts;
using Gesprach.Services.Utility;
using Gesprach.WebSockets.EventHandler;
using Gesprach.WebSockets.WsModels;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using static Gesprach.Common.Enums.FriendEnum;
using static Gesprach.Common.Enums.MessageEnum;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Gesprach.Services.Room
{
    public class MessageService : IMessageService
    {
        private readonly RealtimeEventHandler _handler;
        private readonly FileService _fileService;
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<MessageService> _logger;
        public MessageService(
            RealtimeEventHandler handler,
            FileService fileService,
            GesprachDbContext dbContext,
            ILogger<MessageService> logger)
        {
            _handler = handler;
            _fileService = fileService;
            _dbContext = dbContext;
            _logger = logger;
        }
        /// <summary>
        /// 發送聊天訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <param name="content"></param>
        /// <returns></returns>
        public async Task<ResponseModel> SendMessageAsync(int userId, int roomId, string content)
        {
            // 符合以下條件的字串才是合法：
            // - 最多100字元
            // - 不能全是換行符
            bool isValid = Regex.IsMatch(content ?? "", @"^(?![\r\n]+$)[\s\S]{0,100}$");

            if (!isValid)
            {
                return new(ResponseCode.BAD_PARAMS, "Content must be at most 100 characters and not only line breaks.");
            }

            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 加訊息
                var message = new Data.Entities.Message
                {
                    UserId = userId,
                    RoomId = roomId,
                    Content = content,
                };
                await _dbContext.Messages.AddAsync(message);
                await _dbContext.SaveChangesAsync();
                // 加訊息歷史紀錄
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = message.Id,
                };
                await _dbContext.MessageHistories.AddAsync(messageHistory);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR,ex.Message);
            }

            //發送ws訊息
            var userIdList = await _dbContext.RoomMembers
                .Where(o => o.RoomId == roomId && o.UserId != userId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            await _handler.MessageSendAsync(new MessageSendEvent
            {
                RoomId = roomId,
                TargetUserIds = userIdList,
                Content = content,
                Create = DateTimeHelper.PrunedUtcNow(),
                MessageType = WebSocketTypeEnum.Message_Added_Text
            });

            return new(ResponseCode.SUCCESS);
        }
        /// <summary>
        /// 發送聊天訊息（圖片）
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> SendMessageAsync(int userId, int roomId, string fileName, string contentType, byte[] fileData) 
        {
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }
            var data = await _fileService.SaveMessageFile(fileName, contentType, fileData);
            if (data.StatusCode != ResponseCode.SUCCESS)
            {
                return new(data.StatusCode);
            }
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 加檔案表
                var chatfile = new Chatfile
                {
                    FileName = Path.GetFileName(fileName),
                    FileUrl = data.FileUrl,
                    LastModified = DateTimeHelper.PrunedUtcNow(),
                };
                await _dbContext.Chatfiles.AddAsync(chatfile);
                await _dbContext.SaveChangesAsync();
                // 加訊息表
                var message = new Data.Entities.Message
                {
                    UserId = userId,
                    RoomId = roomId,
                    ChatfileId = chatfile.Id,
                    Type = Common.Enums.MessageEnum.MessageType.image
                };
                await _dbContext.Messages.AddAsync(message);
                await _dbContext.SaveChangesAsync();
                // 加訊息歷史紀錄
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = message.Id,
                };
                await _dbContext.MessageHistories.AddAsync(messageHistory);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }
            //發送ws訊息
            var userIdList = await _dbContext.RoomMembers
                .Where(o => o.RoomId == roomId && o.UserId != userId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            await _handler.MessageSendAsync(new MessageSendEvent
            {
                RoomId = roomId,
                TargetUserIds = userIdList,
                Content = Path.GetFileName(fileName),
                FileUrl = data.FileUrl,
                Create = DateTimeHelper.PrunedUtcNow(),
                MessageType = WebSocketTypeEnum.Message_Added_File
            });

            return new(ResponseCode.SUCCESS);
        }
        public async Task<ResponseDataModel<List<MessageHistoryResponse>>> SyncMessageHistoryAsync(int userId, int historyId)
        {
            var roomList = await _dbContext.RoomMembers
                .Where(rm => rm.UserId == userId)
                .Select(rm => rm.RoomId)
                .ToListAsync();

            var historyList = await _dbContext.MessageHistories
                .Where(mh => roomList.Contains(mh.RoomId) && mh.Id > historyId)
                .OrderBy(mh => mh.Id)
                .Include(mh => mh.Message)
                .AsNoTracking()
                .Select(mh => new MessageHistoryResponse
                {
                    HistoryId = mh.Id,
                    UserId = mh.UserId,
                    RoomId = mh.RoomId,
                    ChatfileId = mh.Message.ChatfileId,
                    MessageId = mh.MessageId,
                    Action = mh.Action,
                    Content = mh.Message.Content ?? string.Empty,
                    Create = mh.Create,
                })
                .ToListAsync();

            if (historyList == null || !historyList.Any())
            {
                return new(ResponseCode.SUCCESS);
            }

            var chatfileIds = historyList.Select(h => h.ChatfileId).Where(id => id.HasValue).Distinct().ToList();
            var chatfileMap = await _dbContext.Chatfiles
                .Where(cf => chatfileIds.Contains(cf.Id))
                .ToDictionaryAsync(cf => cf.Id);

            foreach (var h in historyList)
            {
                if (h.ChatfileId.HasValue && chatfileMap.TryGetValue(h.ChatfileId.Value, out var cf))
                {
                    h.FileName = cf.FileName;
                    h.FileUrl = cf.FileUrl;
                }
            }

            return new(historyList);
        }
        public async Task<ResponseModel> MessageAnchorAsync(int userId, int roomId, int messageId) 
        {
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);

            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }
            roomMember.LastMessageAnchor = messageId;
            
            var existHistory = await _dbContext.MessageHistories
                .FirstOrDefaultAsync(mh => mh.RoomId == roomId && mh.UserId == userId && mh.MessageId == messageId);
            if (existHistory != null)
            {
                return new(ResponseCode.SUCCESS);
            }
            var messageHistory = new MessageHistory
            {
                UserId = userId,
                RoomId = roomId,
                MessageId = messageId,
                Action = MessageHistoryAction.Reed_Anchor
            };
            await _dbContext.MessageHistories.AddAsync(messageHistory);
            await _dbContext.SaveChangesAsync();

            // 自己UserId也要，有多平台
            var roomMemberList = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId && rm.UserId != userId)
                .ToListAsync();

            await _handler.MessageAnchorAsync(new MessageAnchorSendEvent
            {
                TargetUserIds = roomMemberList.Select(o=>o.UserId).ToList(),
                RoomId = roomId,
                UserId = userId,
                MessageAnchorId = messageId,
            });
            return new(ResponseCode.SUCCESS);
        }
    }
}
