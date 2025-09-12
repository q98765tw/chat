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
using Gesprach.WebSockets.WsModels.Message;
using Microsoft.EntityFrameworkCore;
using System.Net.WebSockets;
using System.Text.RegularExpressions;
using static Gesprach.Common.Enums.FriendEnum;
using static Gesprach.Common.Enums.MessageEnum;
using static Gesprach.Common.Enums.RoomEnum;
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
        /// <param name="uuid"></param>
        /// <param name="replyMessageId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> SendMessageAsync(int userId, int roomId, string content, string uuid, int? replyMessageId = null)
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

            // 如果有回覆訊息，要檢查那則訊息是否存在於同一個房間
            if (replyMessageId.HasValue)
            {
                var replyMsgExists = await _dbContext.Messages
                    .AnyAsync(m => m.Id == replyMessageId.Value && m.RoomId == roomId);

                if (!replyMsgExists)
                {
                    return new(ResponseCode.BAD_PARAMS, "回覆的訊息不存在或不屬於該聊天室");
                }
            }

            int messageId;
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 建立訊息
                var message = new Data.Entities.Message
                {
                    UserId = userId,
                    RoomId = roomId,
                    Content = content,
                    ReplyMessageId = replyMessageId,
                    Uuid = uuid,
                };
                await _dbContext.Messages.AddAsync(message);
                await _dbContext.SaveChangesAsync();

                // 建立訊息歷史紀錄
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = message.Id,
                    Action = MessageHistoryAction.SendMessage
                };
                await _dbContext.MessageHistories.AddAsync(messageHistory);
                await _dbContext.SaveChangesAsync();

                messageId = message.Id;
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }

            // 找房間成員
            var userIdList = await _dbContext.RoomMembers
                .Where(o => o.RoomId == roomId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            // WS 推送訊息事件
            await _handler.MessageSendAsync(new MessageSendEvent
            {
                RoomId = roomId,
                UserId = userId,
                MessageId = messageId,
                BundleMessageId = null,
                TargetUserIds = userIdList,
                Content = content,
                Uuid = uuid,
                Create = DateTimeHelper.PrunedUtcNow(),
                MessageType = WebSocketTypeEnum.Message_Added_Text,
                Files = new List<MessageFileDto>(),
                ReplyMessageId = replyMessageId
            });

            // ====== 推送未讀數更新 ======
            // 獲取除了發送者之外的所有房間成員
            var roomMembers = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId && rm.UserId != userId)
                .ToListAsync();

            if (roomMembers.Any())
            {
                // 準備每個用戶的未讀數字典
                var userUnreadCounts = new Dictionary<int, int>();

                foreach (var member in roomMembers)
                {
                    // 獲取該用戶已刪除的訊息ID列表
                    var deletedMessageIds = await _dbContext.MessageHistories
                        .Where(mh => mh.UserId == member.UserId &&
                                     mh.RoomId == roomId &&
                                     mh.Action == MessageHistoryAction.DeleteMessage &&
                                     mh.MessageId.HasValue)
                        .Select(mh => mh.MessageId.Value)
                        .ToListAsync();

                    // 計算未讀數：排除撤回和該用戶已刪除的訊息
                    int unreadCount = await _dbContext.Messages
                        .Where(m => m.RoomId == roomId &&
                                   m.Id > (member.LastMessageAnchor ?? 0) &&
                                   m.State != MessageState.Withdrawn &&          // 排除已撤回訊息
                                   !deletedMessageIds.Contains(m.Id))           // 排除該用戶已刪除的訊息
                        .CountAsync();

                    userUnreadCounts[member.UserId] = unreadCount;
                }

                // 一次性發送所有用戶的未讀數更新
                await _handler.ChatRoomUnreadUpdateNotifyAsync(roomId, userUnreadCounts);
            }

            return new(ResponseCode.SUCCESS);
        }

        /// <summary>
        /// 發送聊天訊息（圖片）
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <param name="remark"></param>
        /// <param name="files"></param>
        /// <param name="uuid"></param>
        /// <param name="replyMessageId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> SendBundleMessageAsync(
            int userId,
            int roomId,
            string? remark,
            List<(string FileName, string ContentType, byte[] FileData)> files,
            string uuid,
            int? replyMessageId = null)
        {
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
                return new(ResponseCode.USER_NOT_FOUND, "用戶不在該聊天室中");

            // 如果有回覆訊息，要檢查是否存在於同一房間
            if (replyMessageId.HasValue)
            {
                var replyMsgExists = await _dbContext.Messages
                    .AnyAsync(m => m.Id == replyMessageId.Value && m.RoomId == roomId);

                if (!replyMsgExists)
                {
                    return new(ResponseCode.BAD_PARAMS, "回覆的訊息不存在或不屬於該聊天室");
                }
            }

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
                    .Where(o => o.RoomId == roomId)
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

                    var messageType = GetMessageType(Path.GetExtension(fileName), contentType);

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
                        OrderIndex = order++,
                        ReplyMessageId = replyMessageId,
                        Uuid = uuid,
                    };
                    await _dbContext.Messages.AddAsync(message);
                    await _dbContext.SaveChangesAsync();

                    createdMessages.Add(message);
                }

                // 建立歷史紀錄
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = null,
                    BundleMessageId = bundle.Id,
                    Action = MessageHistoryAction.SendMessage,
                };
                await _dbContext.MessageHistories.AddAsync(messageHistory);

                await _dbContext.SaveChangesAsync();

                // ✅ 廣播整組 Bundle
                await _handler.MessageSendAsync(new MessageSendEvent
                {
                    RoomId = roomId,
                    UserId = userId,
                    TargetUserIds = targetUserIds,
                    BundleMessageId = bundle.Id,
                    Content = remark,
                    Uuid = uuid,
                    Create = now,
                    MessageType = WebSocketTypeEnum.Message_Added_File,
                    Files = createdMessages.Select(m => new MessageFileDto
                    {
                        MessageId = m.Id,
                        FileName = m.Chatfile.FileName,
                        FileUrl = m.FileUrl,
                        Type = m.Type,
                        Order = m.OrderIndex
                    }).ToList(),
                    ReplyMessageId = replyMessageId
                });

                await transaction.CommitAsync();

                // ====== 推送未讀數更新 ======
                // 獲取除了發送者之外的所有房間成員
                var roomMembers = await _dbContext.RoomMembers
                    .Where(rm => rm.RoomId == roomId && rm.UserId != userId)
                    .ToListAsync();

                if (roomMembers.Any())
                {
                    // 準備每個用戶的未讀數字典
                    var userUnreadCounts = new Dictionary<int, int>();

                    foreach (var member in roomMembers)
                    {
                        // 獲取該用戶已刪除的訊息ID列表
                        var deletedMessageIds = await _dbContext.MessageHistories
                            .Where(mh => mh.UserId == member.UserId &&
                                         mh.RoomId == roomId &&
                                         mh.Action == MessageHistoryAction.DeleteMessage &&
                                         mh.MessageId.HasValue)
                            .Select(mh => mh.MessageId.Value)
                            .ToListAsync();

                        // 計算未讀數：排除撤回和該用戶已刪除的訊息
                        int unreadCount = await _dbContext.Messages
                            .Where(m => m.RoomId == roomId &&
                                       m.Id > (member.LastMessageAnchor ?? 0) &&
                                       m.State != MessageState.Withdrawn &&
                                       !deletedMessageIds.Contains(m.Id))
                            .CountAsync();

                        userUnreadCounts[member.UserId] = unreadCount;
                    }

                    // 一次性發送所有用戶的未讀數更新
                    await _handler.ChatRoomUnreadUpdateNotifyAsync(roomId, userUnreadCounts);
                }

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "發送檔案訊息失敗 UserId: {UserId}, RoomId: {RoomId}", userId, roomId);
                return new(ResponseCode.ERROR, $"發送訊息失敗: {ex.Message}");
            }
        }

        private MessageType GetMessageType(string extension, string contentType)
        {
            var imageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif" };
            var videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mp4", ".mov", ".avi", ".mkv", ".webm" };
            if (imageExtensions.Contains(extension) || contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return MessageType.image;
            }
            else if (videoExtensions.Contains(extension) || contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
            {
                return MessageType.video;
            }
            else
            {
                return MessageType.file; // 預設為一般檔案
            }
        }

        /// <summary>
        /// 歷史訊息(全部)
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="historyId"></param>
        /// <returns></returns>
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
                            MessageId = m.Id,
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
                    // 如果是 bundle，抓 remark
                    content = first.BundleMessage.MessageRemark ?? string.Empty;
                }
                else if (first.Action == MessageHistoryAction.PinMessage && first.MessageId.HasValue)
                {
                    // 如果是置頂訊息，去抓置頂公告本身那筆訊息
                    var pinAnnouncement = await _dbContext.Messages
                        .Where(m => m.RoomId == first.RoomId && m.PinMessageId == first.MessageId)
                        .OrderBy(m => m.Id)
                        .FirstOrDefaultAsync();

                    content = pinAnnouncement?.Content ?? string.Empty;
                }
                else
                {
                    // 否則就是一般訊息的內容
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

                // ReplyMessageId：如果是 bundle，抓第一個有值的 ReplyMessageId
                int? replyMessageIdForOutput = null;
                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    replyMessageIdForOutput = first.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => m.ReplyMessageId)
                        .FirstOrDefault(r => r.HasValue);
                }
                else
                {
                    replyMessageIdForOutput = first.Message?.ReplyMessageId;
                }

                // 取得 Uuid
                string uuidForOutput = string.Empty;
                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    // 如果是 bundle message，取第一個 Message 的 Uuid
                    uuidForOutput = first.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => m.Uuid)
                        .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u))
                        ?? string.Empty;
                }
                else if (first.Message != null)
                {
                    // 如果是置頂訊息動作，需要找到置頂公告本身的 Uuid
                    if (first.Action == MessageHistoryAction.PinMessage)
                    {
                        // 找到以被置頂訊息為 PinMessageId 的置頂公告 Message
                        var pinAnnouncement = await _dbContext.Messages
                            .Where(m => m.RoomId == first.RoomId && m.PinMessageId == first.MessageId)
                            .OrderBy(m => m.Id)
                            .FirstOrDefaultAsync();

                        uuidForOutput = pinAnnouncement?.Uuid ?? string.Empty;
                    }
                    else
                    {
                        // 其他情況直接取 Message 的 Uuid
                        uuidForOutput = first.Message.Uuid ?? string.Empty;
                    }
                }

                result.Add(new MessageHistoryResponse
                {
                    HistoryId = first.Id,
                    UserId = first.UserId,
                    RoomId = first.RoomId,
                    BundleMessageId = first.BundleMessageId,
                    MessageId = messageIdForOutput,
                    ReplyMessageId = replyMessageIdForOutput,
                    Create = first.Create,
                    Action = first.Action,
                    Content = content,
                    Files = files,
                    Uuid = uuidForOutput
                });
            }

            result = result.OrderBy(r => r.HistoryId).ToList();
            return new(result);
        }

        /// <summary>
        /// 已讀錨點
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <param name="messageId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> MessageAnchorAsync(int userId, int roomId, int messageId)
        {
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 檢查訊息是否存在
            var messageExists = await _dbContext.Messages
                .AnyAsync(m => m.Id == messageId && m.RoomId == roomId);
            if (!messageExists)
            {
                return new(ResponseCode.MESSAGE_NOT_FOUND);
            }

            // 檢查是否真的需要更新（避免不必要的更新）
            if (roomMember.LastMessageAnchor >= messageId)
            {
                // 已讀錨點沒有前進，不需要更新
                return new(ResponseCode.MESSAGE_READ);
            }

            // 直接更新已讀錨點
            roomMember.LastMessageAnchor = messageId;
            await _dbContext.SaveChangesAsync();

            // 取得房間成員列表，用於WebSocket通知
            var roomMemberList = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            // 發送已讀錨點WebSocket通知
            await _handler.MessageAnchorAsync(new MessageAnchorSendEvent
            {
                TargetUserIds = roomMemberList,
                RoomId = roomId,
                UserId = userId,
                MessageAnchorId = messageId,
            });

            // ====== 推送未讀數更新 ======
            // 重要：只需要推送給當前用戶，因為其他用戶的未讀數沒有改變
            // 當前用戶標記已讀後，只有他的未讀數會改變

            // 計算當前用戶的新未讀數
            int currentUserUnreadCount = await _dbContext.Messages
                .Where(m => m.RoomId == roomId
                         && m.Id > messageId
                         && m.State == MessageState.Normal) // 排除撤回
                .Where(m => !_dbContext.MessageHistories
                    .Any(h => h.MessageId == m.Id
                           && h.UserId == userId
                           && h.Action == MessageHistoryAction.DeleteMessage)) // 排除「自己刪掉的訊息」
                .CountAsync();


            // 只發送給當前用戶
            var currentUserUnreadCounts = new Dictionary<int, int>
            {
                { userId, currentUserUnreadCount }
            };

            await _handler.ChatRoomUnreadUpdateNotifyAsync(roomId, currentUserUnreadCounts);

            return new ResponseModel(ResponseCode.SUCCESS, "已讀錨點成功");
        }

        public async Task<ResponseDataModel<List<RoomMemberReadStatusDto>>> GetRoomMemberReadStatusAsync(int userId, int roomId)
        {
            // 檢查使用者是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            var memberReadStatus = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId)
                .Select(rm => new RoomMemberReadStatusDto
                {
                    UserId = rm.UserId,
                    LastMessageAnchor = rm.LastMessageAnchor
                })
                .ToListAsync();

            return new(memberReadStatus);
        }

        /// <summary>
        /// 聊天室最新一筆訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<LastChatMessageResponse>>> GetLastMessagesAsync(int userId)
        {
            // 撈聊天室成員，帶出 DeletedAt
            var roomMembers = await _dbContext.RoomMembers
            .Where(rm => rm.UserId == userId
                         && rm.State == RoomEnum.MemberState.Join
                         && rm.Room.State == RoomEnum.RoomState.Normal)
            .Select(rm => new { rm.RoomId, rm.DeletedAt, rm.LastMessageAnchor })
            .ToListAsync();

            var roomIds = roomMembers.Select(rm => rm.RoomId).ToList();

            if (!roomIds.Any())
                return new(ResponseCode.SUCCESS);

            // 查出軟刪除時間對應
            var deletedAtMap = roomMembers.ToDictionary(rm => rm.RoomId, rm => rm.DeletedAt);

            // 該用戶刪除的訊息
            var deletedMessageIds = await _dbContext.MessageHistories
                .Where(mh => mh.UserId == userId &&
                             roomIds.Contains(mh.RoomId) &&
                             mh.Action == MessageHistoryAction.DeleteMessage &&
                             mh.MessageId.HasValue)
                .Select(mh => mh.MessageId.Value)
                .ToListAsync();

            // ====== 計算未讀數 ======
            var unreadPerRoom = await (
                from rm in _dbContext.RoomMembers
                where rm.UserId == userId && roomIds.Contains(rm.RoomId)
                join m in _dbContext.Messages on rm.RoomId equals m.RoomId
                where m.State != MessageState.Withdrawn
                      && !deletedMessageIds.Contains(m.Id)
                      && (rm.LastMessageAnchor == null || m.Id > rm.LastMessageAnchor)
                group m by m.RoomId into g
                select new { RoomId = g.Key, Unread = g.Count() }
            ).ToListAsync();

            var unreadMap = unreadPerRoom.ToDictionary(x => x.RoomId, x => x.Unread);

            // ====== 一次查出每個房間的最後一則訊息 ======
            var lastMessages = await (
                from m in _dbContext.Messages.Include(m => m.Chatfile)
                where roomIds.Contains(m.RoomId)
                      && m.State != MessageState.Withdrawn
                      && !deletedMessageIds.Contains(m.Id)
                group m by m.RoomId into g
                select g.OrderByDescending(m => m.Id).FirstOrDefault()
            ).ToListAsync();

            // 過濾掉軟刪除之前的訊息
            lastMessages = lastMessages
                .Where(m => m != null && (!deletedAtMap[m.RoomId].HasValue || m.Create > deletedAtMap[m.RoomId].Value))
                .ToList();

            var result = new List<LastChatMessageResponse>();

            foreach (var lastMessage in lastMessages.Where(m => m != null))
            {
                var content = new ContentType
                {
                    Type = lastMessage.Type.ToString(),
                    Text = lastMessage.Content ?? string.Empty
                };

                if (lastMessage.Chatfile != null)
                {
                    content.Files.Add(new MessageHistoryFile
                    {
                        ChatfileId = lastMessage.Chatfile.Id,
                        MessageId = lastMessage.Id,
                        FileName = lastMessage.Chatfile.FileName,
                        FileUrl = lastMessage.Chatfile.FileUrl,
                        Order = lastMessage.OrderIndex
                    });
                }

                result.Add(new LastChatMessageResponse
                {
                    RoomId = lastMessage.RoomId,
                    MessageId = lastMessage.Id,
                    SenderId = lastMessage.UserId,
                    Unread = unreadMap.TryGetValue(lastMessage.RoomId, out var unreadCount) ? unreadCount : 0,
                    Create = lastMessage.Create,
                    Content = content
                });
            }

            // 按時間排序
            result = result.OrderByDescending(r => r.Create).ToList();

            return new(result);
        }

        /// <summary>
        /// 個別聊天室歷史訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <param name="historyId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<MessageHistoryResponse>>> GetRoomMessageHistoryAsync(int userId, int roomId, int historyId)
        {
            // 確認使用者是否在該房間
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.UserId == userId && rm.RoomId == roomId);

            if (roomMember == null)
                return new(ResponseCode.USER_NOT_FOUND, "使用者不在此房間");

            DateTime? deletedAt = roomMember.DeletedAt;

            // 撈指定聊天室大於某 HistoryId 的歷史訊息
            var query = _dbContext.MessageHistories
                .Where(mh => mh.RoomId == roomId && mh.Id > historyId);

            // 如果使用者有刪除紀錄，只顯示刪除後的訊息
            if (deletedAt.HasValue)
            {
                query = query.Where(mh => mh.Create >= deletedAt.Value);
            }

            var historyList = await query
                .OrderBy(mh => mh.Id)
                .Include(mh => mh.Message)
                    .ThenInclude(m => m.Chatfile) // 單一訊息檔案
                .Include(mh => mh.Message)
                    .ThenInclude(m => m.BundleMessage)
                .Include(mh => mh.BundleMessage) // 確保可以直接取到 BundleMessage
                    .ThenInclude(bm => bm.Messages)
                        .ThenInclude(m => m.Chatfile) // 取 bundle message 的檔案
                .AsNoTracking()
                .ToListAsync();

            if (!historyList.Any())
                return new(ResponseCode.SUCCESS);

            var result = new List<MessageHistoryResponse>();

            // 用 group 區分單一訊息與 bundle message
            var groupedHistories = historyList.GroupBy(h =>
                h.BundleMessageId.HasValue ? $"bundle_{h.BundleMessageId}" : $"single_{h.Id}"
            );

            foreach (var group in groupedHistories)
            {
                var first = group.First();

                // 準備檔案
                var files = new List<MessageHistoryFile>();

                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    files = first.BundleMessage.Messages
                        .Where(m => m.Chatfile != null)
                        .Select(m => new MessageHistoryFile
                        {
                            ChatfileId = m.Chatfile.Id,
                            MessageId = m.Id,
                            FileName = m.Chatfile.FileName,
                            FileUrl = m.Chatfile.FileUrl,
                            Order = m.OrderIndex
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

                // 內容：BundleMessage -> MessageRemark，否則取單一訊息
                string content = string.Empty;

                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    // 如果是 bundle，抓 remark
                    content = first.BundleMessage.MessageRemark ?? string.Empty;
                }
                else if (first.Action == MessageHistoryAction.PinMessage && first.MessageId.HasValue)
                {
                    // 如果是置頂訊息，去抓置頂公告本身那筆訊息
                    var pinAnnouncement = await _dbContext.Messages
                        .Where(m => m.RoomId == first.RoomId && m.PinMessageId == first.MessageId)
                        .OrderBy(m => m.Id)
                        .FirstOrDefaultAsync();

                    content = pinAnnouncement?.Content ?? string.Empty;
                }
                else
                {
                    // 否則就是一般訊息的內容
                    content = group
                        .Where(h => h.Message != null)
                        .Select(h => h.Message.Content)
                        .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))
                        ?? string.Empty;
                }

                // MessageId：如果是 bundle，抓第一個 message.Id
                int? messageIdForOutput = first.MessageId;
                if (!messageIdForOutput.HasValue && first.BundleMessage != null)
                {
                    messageIdForOutput = first.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => (int?)m.Id)
                        .FirstOrDefault();
                }

                // ReplyMessageId：如果是 bundle，抓第一個有值的 ReplyMessageId
                int? replyMessageIdForOutput = null;
                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    replyMessageIdForOutput = first.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => m.ReplyMessageId)
                        .FirstOrDefault(r => r.HasValue);
                }
                else
                {
                    replyMessageIdForOutput = first.Message?.ReplyMessageId;
                }

                // 取得 Uuid
                string uuidForOutput = string.Empty;
                if (first.BundleMessageId.HasValue && first.BundleMessage != null)
                {
                    // 如果是 bundle message，取第一個 Message 的 Uuid
                    uuidForOutput = first.BundleMessage.Messages
                        ?.OrderBy(m => m.Id)
                        .Select(m => m.Uuid)
                        .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u))
                        ?? string.Empty;
                }
                else if (first.Message != null)
                {
                    // 如果是置頂訊息動作，需要找到置頂公告本身的 Uuid
                    if (first.Action == MessageHistoryAction.PinMessage)
                    {
                        // 找到以被置頂訊息為 PinMessageId 的置頂公告 Message
                        var pinAnnouncement = await _dbContext.Messages
                            .Where(m => m.RoomId == first.RoomId && m.PinMessageId == first.MessageId)
                            .OrderBy(m => m.Id)
                            .FirstOrDefaultAsync();

                        uuidForOutput = pinAnnouncement?.Uuid ?? string.Empty;
                    }
                    else
                    {
                        // 其他情況直接取 Message 的 Uuid
                        uuidForOutput = first.Message.Uuid ?? string.Empty;
                    }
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
                    Files = files,
                    ReplyMessageId = replyMessageIdForOutput,
                    Uuid = uuidForOutput
                });
            }

            result = result.OrderBy(r => r.HistoryId).ToList();
            return new(result);
        }

        /// <summary>
        /// 置頂或取消置頂訊息（不寫入歷程）
        /// </summary>
        public async Task<ResponseModel> SetPinnedMessageAsync(int userId, int roomId, int messageId, bool isPinned)
        {
            // 檢查使用者是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 檢查訊息是否存在
                var message = await _dbContext.Messages
                    .FirstOrDefaultAsync(m => m.Id == messageId && m.RoomId == roomId);
                if (message == null)
                {
                    return new(ResponseCode.MESSAGE_NOT_FOUND);
                }

                // 查找現有的置頂記錄
                var existingPinned = await _dbContext.PinnedMessages
                    .FirstOrDefaultAsync(p => p.RoomId == roomId && p.MessageId == messageId);

                if (isPinned)
                {
                    // 要置頂：如果不存在就新增
                    if (existingPinned == null)
                    {
                        var pinned = new PinnedMessage
                        {
                            RoomId = roomId,
                            MessageId = messageId,
                            UserId = userId,
                        };
                        await _dbContext.PinnedMessages.AddAsync(pinned);
                    }
                    else
                    {
                        // 已經存在 → 更新操作人與時間
                        existingPinned.UserId = userId;
                        _dbContext.PinnedMessages.Update(existingPinned);
                    }
                }
                else
                {
                    // 要取消置頂：如果存在就刪除
                    if (existingPinned != null)
                    {
                        _dbContext.PinnedMessages.Remove(existingPinned);
                    }
                }

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                // 通知房間成員
                var userIdList = await _dbContext.RoomMembers
                    .Where(rm => rm.RoomId == roomId)
                    .Select(rm => rm.UserId)
                    .ToListAsync();

                // content 判斷
                var content = message.Type == MessageType.text
                    ? message.Content
                    : message.FileUrl;

                await _handler.PinnedMessageNotifyAsync(
                    roomId,
                    userId,
                    messageId,
                    isPinned,
                    userIdList,
                    message.Type,
                    content
                );

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }
        }

        /// <summary>
        /// 發送置頂公告訊息
        /// </summary>
        /// <param name="userId">操作使用者ID</param>
        /// <param name="roomId">房間ID</param>
        /// <param name="pinMessageId">被置頂的訊息ID</param>
        /// <param name="uuid"></param>
        /// <param name="content">置頂內容</param>
        public async Task<ResponseModel> SendPinnedAnnouncementAsync(int userId, int roomId, int pinMessageId, string uuid, string content = "")
        {
            // 檢查使用者是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 檢查被置頂的訊息是否存在
                var pinMessage = await _dbContext.Messages
                    .FirstOrDefaultAsync(m => m.Id == pinMessageId && m.RoomId == roomId);
                if (pinMessage == null)
                {
                    return new(ResponseCode.MESSAGE_NOT_FOUND);
                }

                // 如果沒有提供公告內容，使用被置頂訊息的內容
                if (string.IsNullOrEmpty(content))
                {
                    content = pinMessage.Type == MessageType.text
                        ? pinMessage.Content
                        : pinMessage.FileUrl;
                }

                // 創建置頂公告訊息
                var announcementMessage = new Data.Entities.Message
                {
                    RoomId = roomId,
                    UserId = userId,
                    Type = MessageType.pinned,
                    State = MessageState.Normal,
                    Content = content,
                    FileUrl = string.Empty,
                    PinMessageId = pinMessageId, // 關聯被置頂的訊息
                    Uuid = uuid,
                };

                await _dbContext.Messages.AddAsync(announcementMessage);
                await _dbContext.SaveChangesAsync(); // 先保存獲取MessageId

                // 寫入歷程記錄
                var history = new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    MessageId = pinMessageId, // 歷程記錄的是被置頂的原始訊息
                    Action = MessageHistoryAction.PinMessage
                };
                await _dbContext.MessageHistories.AddAsync(history);

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                // 通知房間成員（公告訊息通知）
                var userIdList = await _dbContext.RoomMembers
                    .Where(rm => rm.RoomId == roomId)
                    .Select(rm => rm.UserId)
                    .ToListAsync();

                await _handler.AnnouncementMessageNotifyAsync(
                    roomId,
                    userId,
                    announcementMessage.Id,      // 公告訊息ID
                    pinMessageId,                // 被置頂的原始訊息ID
                    userIdList,
                    pinMessage.Type,
                    content,
                    uuid
                );

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }
        }

        /// <summary>
        /// 置頂訊息列表
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<PinnedMessageResponse>>> GetPinnedMessagesAsync(int userId, int roomId)
        {
            // 檢查使用者是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 找出該使用者刪除的訊息
            var deletedMessageIds = await _dbContext.MessageHistories
                .Where(mh => mh.UserId == userId &&
                             mh.RoomId == roomId &&
                             mh.Action == MessageHistoryAction.DeleteMessage &&
                             mh.MessageId.HasValue)
                .Select(mh => mh.MessageId.Value)
                .ToListAsync();

            var query = from p in _dbContext.PinnedMessages
                        join m in _dbContext.Messages on p.MessageId equals m.Id
                        join messageUser in _dbContext.Users on m.UserId equals messageUser.Id
                        join pinnedUser in _dbContext.Users on p.UserId equals pinnedUser.Id
                        join bm in _dbContext.BundleMessages on m.BundleMessageId equals bm.Id into bundleGroup
                        from bundle in bundleGroup.DefaultIfEmpty()
                        where p.RoomId == roomId
                                && m.State != MessageState.Withdrawn
                                && !deletedMessageIds.Contains(m.Id)
                                && (!roomMember.DeletedAt.HasValue || m.Create >= roomMember.DeletedAt.Value)
                        select new PinnedMessageResponse
                        {
                            MessageId = m.Id,
                            MessageType = m.Type,
                            Content = !string.IsNullOrEmpty(m.FileUrl) && bundle != null
                                     ? (bundle.MessageRemark ?? m.Content)
                                     : m.Content,
                            FileUrl = m.FileUrl,
                            UserId = m.UserId,
                            MessageCreatedAt = m.Create,
                            PinnedByUserId = p.UserId,
                            PinnedByUserName = pinnedUser.NickName,
                            PinTime = p.Create
                        };

            var pinnedMessages = await query.OrderBy(p => p.PinTime).ToListAsync();

            return new(pinnedMessages);
        }

        /// <summary>
        /// 房間基本狀態
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<ChatRoomBaseStateResponse>>> GetChatRoomBaseStateAsync(int userId)
        {
            // 找出使用者所在的房間 (限制 Room.State = Normal, Member.State = Join)
            var userRooms = await _dbContext.RoomMembers
                .Where(rm => rm.UserId == userId
                             && rm.State == RoomEnum.MemberState.Join
                             && rm.Room.State == RoomEnum.RoomState.Normal)
                .Select(rm => new
                {
                    rm.RoomId,
                    rm.LastMessageAnchor,
                    rm.PinTime,
                    RoomType = rm.Room.Type
                })
                .ToListAsync();

            if (!userRooms.Any())
                return new(ResponseCode.SUCCESS);

            var roomIds = userRooms.Select(x => x.RoomId).ToList();

            // 批次計算未讀數
            var unreadPerRoom = await (
                from rm in _dbContext.RoomMembers
                where rm.UserId == userId
                      && roomIds.Contains(rm.RoomId)
                      && rm.State == RoomEnum.MemberState.Join
                join m in _dbContext.Messages on rm.RoomId equals m.RoomId
                where m.UserId != userId
                      && (rm.LastMessageAnchor == null || m.Id > rm.LastMessageAnchor)
                group m by m.RoomId into g
                select new { RoomId = g.Key, Unread = g.Count() }
            ).ToListAsync();
            var unreadMap = unreadPerRoom.ToDictionary(x => x.RoomId, x => x.Unread);

            // 一對一 → 取對方資料
            var peers = await _dbContext.RoomMembers
                .Where(rm => roomIds.Contains(rm.RoomId)
                             && rm.UserId != userId
                             && rm.Room.Type == RoomEnum.RoomType.One
                             && rm.State == RoomEnum.MemberState.Join)
                .Select(rm => new { rm.RoomId, rm.UserId, rm.User.NickName, rm.User.Avatar })
                .ToListAsync();
            var peerMap = peers
                .GroupBy(x => x.RoomId)
                .ToDictionary(g => g.Key, g => g.First());

            // 群組 → 取 Room.Name / Avatar
            var groupRooms = await _dbContext.Rooms
                .Where(r => roomIds.Contains(r.Id)
                            && r.Type == RoomEnum.RoomType.Group
                            && r.State == RoomEnum.RoomState.Normal)
                .Select(r => new { r.Id /*, r.Name, r.Avatar*/ })
                .ToListAsync();
            var groupMap = groupRooms.ToDictionary(r => r.Id, r => r);

            // 組裝結果
            var result = new List<ChatRoomBaseStateResponse>(userRooms.Count);

            foreach (var ur in userRooms)
            {
                var unread = unreadMap.TryGetValue(ur.RoomId, out var urc) ? urc : 0;

                string? roomName = null;
                string? avatarUrl = null;
                int? uid = null;

                if (ur.RoomType == RoomEnum.RoomType.One && peerMap.TryGetValue(ur.RoomId, out var peer))
                {
                    // 一對一
                    uid = peer.UserId;
                }
                else if (ur.RoomType == RoomEnum.RoomType.Group && groupMap.TryGetValue(ur.RoomId, out var group))
                {
                    // 群聊 (之後可帶上群組名稱 / Avatar)
                    // roomName = group.Name;
                    // avatarUrl = group.Avatar;
                }

                result.Add(new ChatRoomBaseStateResponse
                {
                    RoomId = ur.RoomId,
                    Type = ur.RoomType,
                    PinTime = ur.PinTime,
                    RoomName = roomName,
                    AvatarUrl = avatarUrl,
                    AnchorMessageId = ur.LastMessageAnchor,
                    Unread = unread,
                    Uid = uid
                });
            }

            return new(result);
        }

        /// <summary>
        /// 撤回訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="messageId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> WithdrawMessageAsync(int userId, int messageId)
        {
            // 查找訊息
            var message = await _dbContext.Messages
                .Include(m => m.Room)
                .ThenInclude(r => r.RoomMembers)
                .FirstOrDefaultAsync(m => m.Id == messageId);

            if (message == null)
            {
                return new(ResponseCode.MESSAGE_NOT_FOUND);
            }

            // 檢查訊息狀態：已撤回或已刪除的訊息不能再撤回
            if (message.State != MessageState.Normal)
            {
                return new(ResponseCode.BAD_PARAMS, "訊息已被撤回或刪除");
            }

            // 檢查時間限制：例如只能撤回24小時內的訊息
            // var timeLimit = TimeSpan.FromHours(24);
            // if (DateTime.UtcNow - message.Created > timeLimit)
            // {
            //     return new(ResponseCode.BAD_PARAMS, "超過撤回時限");
            // }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 更新訊息狀態為撤回
                message.State = MessageState.Withdrawn;
                message.LastModified = DateTimeHelper.PrunedUtcNow();

                // 記錄撤回動作到歷史表
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = message.RoomId,
                    MessageId = messageId,
                    Action = MessageHistoryAction.WithdrawMessage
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

            // 發送WebSocket通知給所有房間成員
            var roomMemberIds = message.Room.RoomMembers.Select(rm => rm.UserId).ToList();

            await _handler.MessageWithdrawnNotifyAsync(new MessageWithdrawnEvent
            {
                RoomId = message.RoomId,
                MessageId = messageId,
                UserId = userId,
                TargetUserIds = roomMemberIds,
                WithdrawTime = DateTimeHelper.PrunedUtcNow()
            });

            // ====== 推送未讀數更新 ======
            var roomId = message.RoomId;

            var roomMembers = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId && rm.UserId != userId)
                .ToListAsync();

            if (roomMembers.Any())
            {
                var userIds = roomMembers.Select(rm => rm.UserId).ToList();

                // 一次撈出所有刪除紀錄
                var deletedHistory = await _dbContext.MessageHistories
                    .Where(mh => mh.RoomId == roomId &&
                                 userIds.Contains(mh.UserId) &&
                                 mh.Action == MessageHistoryAction.DeleteMessage &&
                                 mh.MessageId.HasValue)
                    .GroupBy(mh => mh.UserId)
                    .Select(g => new
                    {
                        UserId = g.Key,
                        MessageIds = g.Select(mh => mh.MessageId!.Value).ToList()
                    })
                    .ToListAsync();

                // 建立 Dictionary<UserId, HashSet<MessageId>>
                var deletedMap = deletedHistory.ToDictionary(
                    x => x.UserId,
                    x => x.MessageIds.ToHashSet()
                );

                var userUnreadCounts = new Dictionary<int, int>();

                foreach (var member in roomMembers)
                {
                    deletedMap.TryGetValue(member.UserId, out var deletedIds);
                    deletedIds ??= new HashSet<int>();

                    int unreadCount = await _dbContext.Messages
                        .Where(m => m.RoomId == roomId &&
                                   m.Id > (member.LastMessageAnchor ?? 0) &&
                                   m.State != MessageState.Withdrawn &&
                                   !deletedIds.Contains(m.Id))
                        .CountAsync();

                    userUnreadCounts[member.UserId] = unreadCount;
                }

                await _handler.ChatRoomUnreadUpdateNotifyAsync(roomId, userUnreadCounts);
            }

            return new(ResponseCode.SUCCESS, "撤回成功");
        }

        /// <summary>
        /// 刪除訊息（對個人可見）
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="messageId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> DeleteMessageAsync(int userId, int messageId)
        {
            // 查找訊息
            var message = await _dbContext.Messages
                .Include(m => m.Room)
                .FirstOrDefaultAsync(m => m.Id == messageId);

            if (message == null)
            {
                return new(ResponseCode.MESSAGE_NOT_FOUND);
            }

            // 檢查訊息是否已被撤回
            if (message.State == MessageState.Withdrawn)
            {
                return new(ResponseCode.BAD_PARAMS, "已撤回的訊息無法刪除");
            }

            // 檢查用戶是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == message.RoomId && rm.UserId == userId);

            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 檢查該用戶是否已經刪除過這則訊息
            var existingDeleteRecord = await _dbContext.MessageHistories
                .FirstOrDefaultAsync(mh => mh.MessageId == messageId &&
                                          mh.UserId == userId &&
                                          mh.Action == MessageHistoryAction.DeleteMessage);

            if (existingDeleteRecord != null)
            {
                return new(ResponseCode.BAD_PARAMS, "訊息已被刪除");
            }

            try
            {
                // 記錄刪除動作到歷史表（每個用戶可以有自己的刪除記錄）
                var messageHistory = new MessageHistory
                {
                    UserId = userId,
                    RoomId = message.RoomId,
                    MessageId = messageId,
                    Action = MessageHistoryAction.DeleteMessage
                };

                await _dbContext.MessageHistories.AddAsync(messageHistory);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                return new(ResponseCode.ERROR, ex.Message);
            }

            // 發送WebSocket通知（只發送給刪除者）
            await _handler.MessageDeletedNotifyAsync(new MessageDeletedEvent
            {
                RoomId = message.RoomId,
                MessageId = messageId,
                UserId = userId,
                DeleteTime = DateTimeHelper.PrunedUtcNow()
            });

            return new(ResponseCode.SUCCESS, "刪除成功");
        }

        /// <summary>
        /// 刪除聊天室紀錄（軟刪除）
        /// </summary>
        public async Task<ResponseModel> HideRoomForUserAsync(int userId, int roomId)
        {
            var rm = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(x => x.UserId == userId && x.RoomId == roomId);
            if (rm == null)
                return new(ResponseCode.USER_NOT_FOUND, "使用者不在該聊天室內");

            using var tx = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 取當前房最新訊息 Id（用來重置未讀基準）
                var lastMsgId = await _dbContext.Messages
                    .Where(m => m.RoomId == roomId)
                    .OrderByDescending(m => m.Id)
                    .Select(m => (int?)m.Id)
                    .FirstOrDefaultAsync() ?? 0;

                rm.DeletedAt = DateTime.UtcNow;
                rm.LastMessageAnchor = lastMsgId; // 重置未讀，避免舊訊息被算進未讀
                _dbContext.RoomMembers.Update(rm);
                await _dbContext.SaveChangesAsync();

                //（選擇性）寫一筆歷程，代表「我把對話隱藏了」
                await _dbContext.MessageHistories.AddAsync(new MessageHistory
                {
                    UserId = userId,
                    RoomId = roomId,
                    Action = MessageHistoryAction.DeleteRoomMessage,
                });
                await _dbContext.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }

            // 發送 WebSocket 通知給該用戶的所有裝置，使用前端傳入的 webSocketId
            await _handler.SendToUserAsync(
                userId,
                new { roomId, message = "聊天室訊息已刪除" },
                $"{userId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                WebSocketTypeEnum.DeleteRoomMessages
            );

            return new ResponseModel(ResponseCode.SUCCESS, "聊天室訊息已刪除");
        }
    }
}
