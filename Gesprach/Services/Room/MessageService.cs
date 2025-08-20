using Foundatio.Messaging;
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

        string FoldName = "uploads/";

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

            //發送ws訊息
            var userIdList = await _dbContext.RoomMembers
                .Where(o => o.RoomId == roomId && o.UserId != userId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            await _handler.MessageSendAsync(new MessageSendEvent
            {
                RoomId = roomId,
                UserId = userId,
                BundleMessageId = null,
                TargetUserIds = userIdList,
                Content = content,
                Create = DateTimeHelper.PrunedUtcNow(),
                MessageType = WebSocketTypeEnum.Message_Added_Text,
                Files = new List<MessageFileDto>(), // 空清單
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

                var createdMessages = new List<Data.Entities.Message>();
                int order = 1;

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
                    var message = new Data.Entities.Message
                    {
                        UserId = userId,
                        RoomId = roomId,
                        ChatfileId = chatfile.Id,
                        Type = messageType,
                        BundleMessageId = bundle.Id,
                        State = MessageState.Normal,
                        Content = string.Empty,
                        FileUrl = fileSaveResult.FileUrl,
                        OrderIndex = order++ // 設定順序
                    };
                    await _dbContext.Messages.AddAsync(message);
                    await _dbContext.SaveChangesAsync();

                    createdMessages.Add(message);
                }

                // 只新增一個 MessageHistory，MessageId 設為 null
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = null, // Bundle 訊息不關聯特定單一訊息
                    BundleMessageId = bundle.Id,
                    Action = MessageHistoryAction.SendMessage,
                };
                await _dbContext.MessageHistories.AddAsync(messageHistory);

                await _dbContext.SaveChangesAsync();

                // ✅ 一次廣播整組 Bundle
                await _handler.MessageSendAsync(new MessageSendEvent
                {
                    RoomId = roomId,
                    UserId = userId,
                    TargetUserIds = targetUserIds,
                    BundleMessageId = bundle.Id,
                    Content = remark,
                    Create = now,
                    MessageType = WebSocketTypeEnum.Message_Added_File,
                    Files = createdMessages.Select(m => new MessageFileDto
                    {
                        MessageId = m.Id,
                        FileName = m.Chatfile.FileName,
                        FileUrl = m.FileUrl,
                        Type = m.Type,
                        Order = m.OrderIndex // 使用 OrderIndex 作為檔案順序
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
                    .ThenInclude(m => m.Chatfile) // 單一訊息檔案
                .Include(mh => mh.Message)
                    .ThenInclude(m => m.BundleMessage)
                .Include(mh => mh.BundleMessage) // 確保可以直接取到 BundleMessage
                    .ThenInclude(bm => bm.Messages) // 取底下的所有 Message
                        .ThenInclude(m => m.Chatfile) // 取 bundle message 的檔案
                .AsNoTracking()
                .ToListAsync();

            if (!historyList.Any())
                return new(ResponseCode.SUCCESS);

            var result = new List<MessageHistoryResponse>();

            var groupedHistories = historyList.GroupBy(h =>
                h.BundleMessageId.HasValue ? $"bundle_{h.BundleMessageId}" : $"single_{h.Id}"
            );

            foreach (var group in groupedHistories)
            {
                var first = group.First();

                // 單一訊息或 bundle 訊息檔案
                var files = new List<MessageHistoryFile>();

                // 如果是 bundle message，把底下所有 Message 的 Chatfile 都抓出來
                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    files = first.BundleMessage.Messages
                        .Where(m => m.Chatfile != null)
                        .Select(m => new MessageHistoryFile
                        {
                            ChatfileId = m.Chatfile.Id,
                            FileName = m.Chatfile.FileName,
                            FileUrl = m.Chatfile.FileUrl,
                            Order = m.OrderIndex // 使用 OrderIndex 作為檔案順序
                        })
                        .Distinct()
                        .ToList();
                }
                else
                {
                    files = group
                        .Where(h => h.Message?.Chatfile != null)
                        .Select(h => new MessageHistoryFile
                        {
                            ChatfileId = h.Message.Chatfile.Id,
                            FileName = h.Message.Chatfile.FileName,
                            FileUrl = h.Message.Chatfile.FileUrl
                        })
                        .Distinct()
                        .ToList();
                }

                string content = string.Empty;
                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    content = first.BundleMessage.MessageRemark ?? string.Empty;
                }
                else
                {
                    content = group
                        .Where(h => h.Message != null)
                        .Select(h => h.Message.Content)
                        .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))
                        ?? string.Empty;
                }

                // 如果 MessageId 為 null 且有 BundleMessage，就抓第一個 Message.Id
                int? messageIdForOutput = first.MessageId;
                if (!messageIdForOutput.HasValue && first.BundleMessage != null)
                {
                    messageIdForOutput = first.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => (int?)m.Id)
                        .FirstOrDefault();
                }

                result.Add(new MessageHistoryResponse
                {
                    HistoryId = first.Id,
                    UserId = first.UserId,
                    RoomId = first.RoomId,
                    BundleMessageId = first.BundleMessageId,
                    MessageId = messageIdForOutput,
                    Create = first.Create,
                    Action = first.Action,
                    Content = content,
                    Files = files
                });
            }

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

        /// <summary>
        /// 聊天室最新一筆訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<LastChatMessageResponse>>> GetLastMessagesAsync(int userId)
        {
            // 先找到該用戶所有加入的聊天室
            var roomIds = await _dbContext.RoomMembers
                .Where(rm => rm.UserId == userId)
                .Select(rm => rm.RoomId)
                .ToListAsync();

            if (!roomIds.Any())
                return new(ResponseCode.SUCCESS);

            // 找出每個聊天室最新的一筆歷程 Id
            var lastHistoryIds = await _dbContext.MessageHistories
                .Where(mh => roomIds.Contains(mh.RoomId))
                .GroupBy(mh => mh.RoomId)
                .Select(g => new
                {
                    RoomId = g.Key,
                    LastHistoryId = g.Max(mh => mh.Id)
                })
                .ToListAsync();

            var targetIds = lastHistoryIds.Select(x => x.LastHistoryId).ToList();

            // 撈詳細歷程 (附帶 Message / BundleMessage / Chatfile)
            var histories = await _dbContext.MessageHistories
                .Where(mh => targetIds.Contains(mh.Id))
                .Include(mh => mh.Message)
                    .ThenInclude(m => m.Chatfile)
                .Include(mh => mh.BundleMessage)
                    .ThenInclude(bm => bm.Messages)
                        .ThenInclude(m => m.Chatfile)
                .AsNoTracking()
                .ToListAsync();

            // 預先把使用者在每個聊天室的 LastMessageAnchor 撈出來
            var userAnchors = await _dbContext.RoomMembers
                .Where(rm => rm.UserId == userId && roomIds.Contains(rm.RoomId))
                .Select(rm => new { rm.RoomId, rm.LastMessageAnchor })
                .ToListAsync();

            // 預先把每個聊天室的成員數撈出來
            var memberCounts = await _dbContext.RoomMembers
                .Where(rm => roomIds.Contains(rm.RoomId))
                .GroupBy(rm => rm.RoomId)
                .Select(g => new { RoomId = g.Key, Count = g.Count() })
                .ToListAsync();

            // 預先抓一對一的對象 (房間名稱/頭像)
            // 之後加入群組考慮改成只回群組的房間名稱/頭像
            var targetUsers = await _dbContext.RoomMembers
                .Where(rm => roomIds.Contains(rm.RoomId) && rm.UserId != userId)
                .Select(rm => new
                {
                    rm.RoomId,
                    rm.User.NickName,
                    rm.User.Avatar
                })
                .ToListAsync();

            var result = new List<LastChatMessageResponse>();

            foreach (var h in histories)
            {
                // 處理訊息內容
                string content = string.Empty;
                if (h.BundleMessageId.HasValue && h.BundleMessage != null)
                {
                    content = h.BundleMessage.MessageRemark
                        ?? h.BundleMessage.Messages
                            ?.Select(m => m.Content)
                            .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))
                        ?? string.Empty;
                }
                else
                {
                    content = h.Message?.Content ?? string.Empty;
                }

                // 處理檔案
                var files = new List<MessageHistoryFile>();
                if (h.BundleMessageId.HasValue && h.BundleMessage != null)
                {
                    files = h.BundleMessage.Messages
                        .Where(m => m.Chatfile != null)
                        .Select(m => new MessageHistoryFile
                        {
                            ChatfileId = m.Chatfile.Id,
                            FileName = m.Chatfile.FileName,
                            FileUrl = m.Chatfile.FileUrl
                        })
                        .DistinctBy(f => f.ChatfileId)
                        .ToList();
                }
                else if (h.Message?.Chatfile != null)
                {
                    files.Add(new MessageHistoryFile
                    {
                        ChatfileId = h.Message.Chatfile.Id,
                        FileName = h.Message.Chatfile.FileName,
                        FileUrl = h.Message.Chatfile.FileUrl
                    });
                }

                // 處理 MessageId
                int? messageIdForOutput = h.MessageId;
                if (!messageIdForOutput.HasValue && h.BundleMessage != null)
                {
                    messageIdForOutput = h.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => (int?)m.Id)
                        .FirstOrDefault();
                }

                // 成員數
                var memberCount = memberCounts.FirstOrDefault(x => x.RoomId == h.RoomId)?.Count ?? 0;

                // 未讀數
                var lastAnchor = userAnchors.FirstOrDefault(x => x.RoomId == h.RoomId)?.LastMessageAnchor;
                int unreadCount;
                if (lastAnchor.HasValue)
                {
                    unreadCount = await _dbContext.Messages
                        .Where(m => m.RoomId == h.RoomId && m.Id > lastAnchor.Value)
                        .CountAsync();
                }
                else
                {
                    unreadCount = await _dbContext.Messages
                        .Where(m => m.RoomId == h.RoomId)
                        .CountAsync();
                }

                // 房間名稱 / 頭像 (一對一 → 取另一個成員)
                var targetUser = targetUsers.FirstOrDefault(x => x.RoomId == h.RoomId);
                var roomName = targetUser?.NickName ?? string.Empty;
                var roomAvatar = targetUser?.Avatar ?? string.Empty;

                result.Add(new LastChatMessageResponse
                {
                    RoomId = h.RoomId,
                    HistoryId = h.Id,
                    MessageId = messageIdForOutput,
                    UserId = h.UserId,
                    Content = content,
                    Files = files,
                    Create = h.Create,
                    MemberCount = memberCount,
                    Unread = unreadCount,
                    RoomName = roomName,
                    RoomAvatar = FoldName + roomAvatar
                });
            }

            // 按建立時間排序
            result = result.OrderByDescending(r => r.Create).ToList();

            return new(result);
        }

    }
}
