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
            // 驗證內容
            bool isValid = Regex.IsMatch(content ?? "", @"^(?![\r\n]+$)[\s\S]{0,100}$");
            if (!isValid)
            {
                return new(ResponseCode.BAD_PARAMS, "Content must be at most 100 characters and not only line breaks.");
            }

            // 檢查使用者是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            int historyId;
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 建立訊息
                var message = new Data.Entities.Message
                {
                    UserId = userId,
                    RoomId = roomId,
                    Content = content,
                };
                await _dbContext.Messages.AddAsync(message);
                await _dbContext.SaveChangesAsync();

                // 建立訊息歷史紀錄
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = message.Id,
                };
                await _dbContext.MessageHistories.AddAsync(messageHistory);
                await _dbContext.SaveChangesAsync();

                // 取出該歷程 ID
                historyId = messageHistory.Id;
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }

            // 找出其他房間成員
            var targetUserIds = await _dbContext.RoomMembers
                .Where(o => o.RoomId == roomId && o.UserId != userId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            // 發送 WS：統一用 SyncMessageHistory(10) 推送，並帶 historyId
            await _handler.MessageSendAsync(new MessageSendEvent
            {
                RoomId = roomId,
                UserId = userId,
                BundleMessageId = null,
                TargetUserIds = targetUserIds,
                Content = content,
                Create = DateTimeHelper.PrunedUtcNow(),
                MessageType = WebSocketTypeEnum.SyncMessageHistory, // 統一使用 10 號事件
                HistoryId = historyId, // 帶上歷程 ID
                Files = new List<MessageFileDto>()
            });

            return new(ResponseCode.SUCCESS);
        }

        /// <summary>
        /// 發送聊天訊息（圖片）
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> SendBundleMessageAsync(int userId, int roomId, string? remark, List<(string FileName, string ContentType, byte[] FileData)> files)
        {
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
                return new(ResponseCode.USER_NOT_FOUND, "用戶不在該聊天室中");

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var now = DateTimeHelper.PrunedUtcNow();
                var bundle = new BundleMessage
                {
                    MessageRemark = remark,
                };
                await _dbContext.BundleMessages.AddAsync(bundle);
                await _dbContext.SaveChangesAsync();

                var targetUserIds = await _dbContext.RoomMembers
                    .Where(o => o.RoomId == roomId && o.UserId != userId)
                    .Select(rm => rm.UserId)
                    .ToListAsync();

                var createdMessages = new List<Message>();
                var historyIds = new List<int>(); // 收集所有歷程 ID

                foreach (var (fileName, contentType, fileData) in files)
                {
                    var fileSaveResult = await _fileService.SaveMessageFile(fileName, contentType, fileData);
                    if (fileSaveResult.StatusCode != ResponseCode.SUCCESS)
                    {
                        await transaction.RollbackAsync();
                        return new(fileSaveResult.StatusCode, "檔案儲存失敗");
                    }

                    var chatfile = new Chatfile
                    {
                        FileName = Path.GetFileName(fileName),
                        FileUrl = fileSaveResult.FileUrl,
                        LastModified = now
                    };
                    await _dbContext.Chatfiles.AddAsync(chatfile);
                    await _dbContext.SaveChangesAsync();

                    var messageType = MessageType.image; // 這裡可以判斷檔案類型
                    var message = new Message
                    {
                        UserId = userId,
                        RoomId = roomId,
                        ChatfileId = chatfile.Id,
                        Type = messageType,
                        BundleMessageId = bundle.Id,
                        State = MessageState.Normal,
                        Content = string.Empty,
                        FileUrl = fileSaveResult.FileUrl,
                    };
                    await _dbContext.Messages.AddAsync(message);
                    await _dbContext.SaveChangesAsync();
                    createdMessages.Add(message);

                    var messageHistory = new MessageHistory
                    {
                        UserId = userId,
                        RoomId = roomId,
                        MessageId = message.Id,
                        BundleMessageId = bundle.Id,
                        Action = MessageHistoryAction.SendMessage,
                    };
                    await _dbContext.MessageHistories.AddAsync(messageHistory);
                    await _dbContext.SaveChangesAsync();
                    historyIds.Add(messageHistory.Id); // 收集歷程 ID
                }

                // ✅ 統一使用 SyncMessageHistory 事件廣播整組 Bundle
                await _handler.MessageSendAsync(new MessageSendEvent
                {
                    RoomId = roomId,
                    UserId = userId,
                    TargetUserIds = targetUserIds,
                    BundleMessageId = bundle.Id,
                    Content = remark,
                    Create = now,
                    MessageType = WebSocketTypeEnum.SyncMessageHistory, // 改為統一事件
                    HistoryId = historyIds.FirstOrDefault(), // 使用第一個歷程 ID 作為代表，或可以傳遞所有 ID
                    Files = createdMessages.Select(m => new MessageFileDto
                    {
                        MessageId = m.Id,
                        FileName = m.Chatfile.FileName,
                        FileUrl = m.FileUrl,
                        Type = m.Type
                    }).ToList()
                });

                await transaction.CommitAsync();
                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "發送檔案訊息失敗 UserId: {UserId}, RoomId: {RoomId}", userId, roomId);
                return new(ResponseCode.ERROR, $"發送訊息失敗: {ex.Message}");
            }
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
                    .ThenInclude(m => m.BundleMessage)   // 連帶讀 BundleMessage
                .AsNoTracking()
                .ToListAsync();

            if (!historyList.Any())
                return new(ResponseCode.SUCCESS);

            // 修正：確保 Message 不為 null 再處理檔案
            var chatfileIds = historyList
                .Where(h => h.Message != null && h.Message.ChatfileId.HasValue)
                .Select(h => h.Message.ChatfileId.Value)
                .Distinct()
                .ToList();

            var chatfileMap = new Dictionary<int, Chatfile>();
            if (chatfileIds.Any())
            {
                chatfileMap = await _dbContext.Chatfiles
                    .Where(cf => chatfileIds.Contains(cf.Id))
                    .ToDictionaryAsync(cf => cf.Id);
            }

            var result = new List<MessageHistoryResponse>();

            // 改用不同的群組策略
            var groupedHistories = historyList.GroupBy(h =>
                h.BundleMessageId.HasValue ? $"bundle_{h.BundleMessageId}" : $"single_{h.Id}"
            );

            foreach (var group in groupedHistories)
            {
                var first = group.First();

                // 只處理該群組內的檔案，不是所有檔案
                var files = group
                    .Where(h => h.Message != null && h.Message.ChatfileId.HasValue)
                    .Select(h =>
                    {
                        if (chatfileMap.TryGetValue(h.Message.ChatfileId.Value, out var cf))
                        {
                            return new MessageHistoryFile
                            {
                                ChatfileId = cf.Id,
                                FileName = cf.FileName,
                                FileUrl = cf.FileUrl
                            };
                        }
                        return null;
                    })
                    .Where(f => f != null)
                    .ToList();

                // 處理內容
                string content = string.Empty;
                if (first.BundleMessageId.HasValue && first.Message?.BundleMessage != null)
                {
                    content = first.Message.BundleMessage.MessageRemark ?? string.Empty;
                }
                else
                {
                    content = group
                        .Where(h => h.Message != null)
                        .Select(h => h.Message.Content)
                        .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))
                        ?? string.Empty;
                }

                result.Add(new MessageHistoryResponse
                {
                    HistoryId = first.Id,
                    UserId = first.UserId,
                    RoomId = first.RoomId,
                    BundleMessageId = first.BundleMessageId,
                    MessageId = first.MessageId,
                    Create = first.Create,
                    Action = first.Action,
                    Content = content,
                    Files = files
                });
            }

            // 最後按 HistoryId 排序
            result = result.OrderBy(r => r.HistoryId).ToList();

            return new(result);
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

            // 取得歷程 ID
            int historyId = messageHistory.Id;

            // 找出其他房間成員（不包含自己）
            var roomMemberList = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId && rm.UserId != userId)
                .ToListAsync();

            // 統一使用 SyncMessageHistory 事件
            await _handler.MessageAnchorAsync(new MessageAnchorSendEvent
            {
                TargetUserIds = roomMemberList.Select(o => o.UserId).ToList(),
                RoomId = roomId,
                UserId = userId,
                MessageAnchorId = messageId,
                HistoryId = historyId // 加入歷程 ID
            });

            return new(ResponseCode.SUCCESS);
        }
    }
}
