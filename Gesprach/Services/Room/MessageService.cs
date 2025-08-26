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
        public async Task<ResponseModel?> SendMessageAsync(int userId, int roomId, string content)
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

                messageId = message.Id;
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }

            // 發送 WebSocket 訊息
            var userIdList = await _dbContext.RoomMembers
                .Where(o => o.RoomId == roomId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            await _handler.MessageSendAsync(new MessageSendEvent
            {
                RoomId = roomId,
                UserId = userId,
                MessageId = messageId,
                BundleMessageId = null,
                TargetUserIds = userIdList,
                Content = content,
                Create = DateTimeHelper.PrunedUtcNow(),
                MessageType = WebSocketTypeEnum.Message_Added_Text,
                Files = new List<MessageFileDto>(),
            });

            // 返回 null，表示不需要自動回覆
            return null;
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
                        Order = m.OrderIndex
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

        /// <summary>
        /// 已讀錨點
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <param name="messageId"></param>
        /// <returns></returns>
        public async Task<ResponseModel?> MessageAnchorAsync(int userId, int roomId, int messageId)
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
                // 如果已存在歷史記錄，仍然要發送 WebSocket 通知，但不需要自動回覆
                var existingRoomMemberList = await _dbContext.RoomMembers
                    .Where(rm => rm.RoomId == roomId)
                    .ToListAsync();

                await _handler.MessageAnchorAsync(new MessageAnchorSendEvent
                {
                    TargetUserIds = existingRoomMemberList.Select(o => o.UserId).ToList(),
                    RoomId = roomId,
                    UserId = userId,
                    MessageAnchorId = messageId,
                    HistoryId = existHistory.Id
                });

                return null; // 返回 null，表示不需要自動回覆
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

            // 找出房間成員
            var roomMemberList = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId)
                .ToListAsync();

            await _handler.MessageAnchorAsync(new MessageAnchorSendEvent
            {
                TargetUserIds = roomMemberList.Select(o => o.UserId).ToList(),
                RoomId = roomId,
                UserId = userId,
                MessageAnchorId = messageId,
                HistoryId = historyId
            });

            // 返回 null，表示不需要自動回覆
            return null;
        }

        /// <summary>
        /// 聊天室最新一筆訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<LastChatMessageResponse>>> GetLastMessagesAsync(int userId)
        {
            // 取得使用者所在房間
            var roomIds = await _dbContext.RoomMembers
                .Where(rm => rm.UserId == userId)
                .Select(rm => rm.RoomId)
                .ToListAsync();

            if (roomIds.Count == 0)
                return new(ResponseCode.SUCCESS);

            // 找出各房間最後一筆歷程 Id
            var lastHistoryPerRoom = await _dbContext.MessageHistories
                .Where(mh => roomIds.Contains(mh.RoomId))
                .GroupBy(mh => mh.RoomId)
                .Select(g => new { RoomId = g.Key, LastHistoryId = g.Max(mh => mh.Id) })
                .ToListAsync();

            var lastHistoryIds = lastHistoryPerRoom.Select(x => x.LastHistoryId).ToList();

            // 撈最後歷程詳細（含 Message / BundleMessage / Chatfile）
            var histories = await _dbContext.MessageHistories
                .Where(mh => lastHistoryIds.Contains(mh.Id))
                .Include(mh => mh.Message)
                    .ThenInclude(m => m.Chatfile)
                .Include(mh => mh.BundleMessage)
                    .ThenInclude(bm => bm.Messages)
                        .ThenInclude(m => m.Chatfile)
                .AsNoTracking()
                .ToListAsync();

            // 批次取得：成員數、自己在各房的錨點、對象使用者（1 對 1）
            var memberCounts = await _dbContext.RoomMembers
                .Where(rm => roomIds.Contains(rm.RoomId))
                .GroupBy(rm => rm.RoomId)
                .Select(g => new { RoomId = g.Key, Count = g.Count() })
                .ToListAsync();
            var memberCountMap = memberCounts.ToDictionary(x => x.RoomId, x => x.Count);

            // 批次取得：自己在各房的錨點 + 釘選時間
            var anchorsAndPin = await _dbContext.RoomMembers
                .Where(rm => rm.UserId == userId && roomIds.Contains(rm.RoomId))
                .Select(rm => new { rm.RoomId, rm.LastMessageAnchor, rm.PinTime })
                .ToListAsync();
            var anchorMap = anchorsAndPin.ToDictionary(x => x.RoomId, x => x.LastMessageAnchor);
            var pinMap = anchorsAndPin.ToDictionary(x => x.RoomId, x => x.PinTime);

            var peers = await _dbContext.RoomMembers
                .Where(rm => roomIds.Contains(rm.RoomId) && rm.UserId != userId)
                .Select(rm => new { rm.RoomId, rm.User.NickName, rm.User.Avatar })
                .ToListAsync();
            var peerMap = peers
                .GroupBy(x => x.RoomId)
                .ToDictionary(g => g.Key, g => g.First()); // 1 對 1，拿第一個即可

            // 批次計算未讀數（只算非自己訊息，且 > LastMessageAnchor）
            var unreadPerRoom = await (
                from rm in _dbContext.RoomMembers
                where rm.UserId == userId && roomIds.Contains(rm.RoomId)
                join m in _dbContext.Messages on rm.RoomId equals m.RoomId
                where m.UserId != userId
                      && (rm.LastMessageAnchor == null || m.Id > rm.LastMessageAnchor)
                group m by m.RoomId into g
                select new { RoomId = g.Key, Unread = g.Count() }
            ).ToListAsync();
            var unreadMap = unreadPerRoom.ToDictionary(x => x.RoomId, x => x.Unread);

            // 組裝結果
            var result = new List<LastChatMessageResponse>(histories.Count);

            foreach (var h in histories)
            {
                // 內容：Bundle 優先 MessageRemark
                string content = string.Empty;
                if (h.BundleMessageId.HasValue && h.BundleMessage != null)
                {
                    content = h.BundleMessage.MessageRemark
                           ?? h.BundleMessage.Messages?
                                .Select(m => m.Content)
                                .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))
                           ?? string.Empty;
                }
                else
                {
                    content = h.Message?.Content ?? string.Empty;
                }

                // 檔案
                var files = new List<MessageHistoryFile>();
                if (h.BundleMessageId.HasValue && h.BundleMessage != null)
                {
                    files = h.BundleMessage.Messages
                        .Where(m => m.Chatfile != null)
                        .Select(m => new MessageHistoryFile
                        {
                            ChatfileId = m.Chatfile.Id,
                            MessageId = m.Id,
                            FileName = m.Chatfile.FileName,
                            FileUrl = m.Chatfile.FileUrl,
                            Order = m.OrderIndex
                        })
                        .OrderBy(f => f.Order) // 確保有序
                        .ToList();
                }
                else if (h.Message?.Chatfile != null)
                {
                    files.Add(new MessageHistoryFile
                    {
                        ChatfileId = h.Message.Chatfile.Id,
                        MessageId = h.Message.Id,
                        FileName = h.Message.Chatfile.FileName,
                        FileUrl = h.Message.Chatfile.FileUrl,
                        Order = h.Message.OrderIndex
                    });
                }


                // MessageId：若為捆訊息，取該捆中最早的一則 Message.Id
                int? messageIdForOutput = h.MessageId;
                if (!messageIdForOutput.HasValue && h.BundleMessage?.Messages != null)
                {
                    messageIdForOutput = h.BundleMessage.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => (int?)m.Id)
                        .FirstOrDefault();
                }

                // 成員數
                var memberCount = memberCountMap.TryGetValue(h.RoomId, out var mc) ? mc : 0;

                // 未讀數
                var unread = unreadMap.TryGetValue(h.RoomId, out var ur) ? ur : 0;

                // 房名/頭像（1 對 1）
                string roomName = string.Empty;
                string roomAvatar = string.Empty;
                if (peerMap.TryGetValue(h.RoomId, out var peer))
                {
                    roomName = peer?.NickName ?? string.Empty;
                    roomAvatar = peer?.Avatar ?? string.Empty;
                }

                result.Add(new LastChatMessageResponse
                {
                    RoomId = h.RoomId,
                    HistoryId = h.Id,
                    MessageId = messageIdForOutput,
                    UserId = h.UserId,
                    Content = content ?? string.Empty,
                    Unread = unread,
                    MemberCount = memberCount,
                    RoomName = roomName ?? string.Empty,
                    RoomAvatar = FoldName + roomAvatar ?? string.Empty,
                    Files = files,
                    Create = h.Create,
                    PinTime = pinMap.TryGetValue(h.RoomId, out var pt) ? pt : null
                });
            }

            // 依建立時間倒序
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
        public async Task<ResponseDataModel<List<MessageHistoryResponse>>> GetRoomMessageHistoryAsync(
            int userId, int roomId, int historyId)
        {
            // 確認使用者是否在該房間
            bool isMember = await _dbContext.RoomMembers
                .AnyAsync(rm => rm.UserId == userId && rm.RoomId == roomId);

            if (!isMember)
                return new(ResponseCode.USER_NOT_FOUND, "使用者不在此房間");

            // 撈指定聊天室大於某 HistoryId 的歷史訊息
            var historyList = await _dbContext.MessageHistories
                .Where(mh => mh.RoomId == roomId && mh.Id > historyId)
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

                // MessageId：如果是 bundle，抓第一個 message.Id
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

        /// <summary>
        /// 置頂或取消置頂訊息
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <param name="messageId"></param>
        /// <param name="isPinned">true: 置頂, false: 取消置頂</param>
        /// <returns></returns>
        public async Task<ResponseModel?> SetPinnedMessageAsync(int userId, int roomId, int messageId, bool isPinned)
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
                    // 如果已經存在就不用做任何事（或者更新操作人和時間）
                    else
                    {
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
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR, ex.Message);
            }

            // 通知房間成員
            var userIdList = await _dbContext.RoomMembers
                .Where(rm => rm.RoomId == roomId)
                .Select(rm => rm.UserId)
                .ToListAsync();

            await _handler.PinnedMessageNotifyAsync(roomId, userId, messageId, isPinned, userIdList);

            return null;
        }

        /// <summary>
        /// 置頂訊息列表
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roomId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<List<PinnedMessageDto>>> GetPinnedMessagesAsync(int userId, int roomId)
        {
            // 檢查使用者是否在房間中
            var roomMember = await _dbContext.RoomMembers
                .FirstOrDefaultAsync(rm => rm.RoomId == roomId && rm.UserId == userId);
            if (roomMember == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            var query = from p in _dbContext.PinnedMessages
                        join m in _dbContext.Messages on p.MessageId equals m.Id
                        join messageUser in _dbContext.Users on m.UserId equals messageUser.Id
                        join pinnedUser in _dbContext.Users on p.UserId equals pinnedUser.Id
                        join bm in _dbContext.BundleMessages on m.BundleMessageId equals bm.Id into bundleGroup
                        from bundle in bundleGroup.DefaultIfEmpty()
                        where p.RoomId == roomId
                        select new PinnedMessageDto
                        {
                            MessageId = m.Id,
                            Content = !string.IsNullOrEmpty(m.FileUrl) && bundle != null
                                     ? (bundle.MessageRemark ?? m.Content)
                                     : m.Content,
                            FileUrl = m.FileUrl,
                            UserId = m.UserId ?? 0,
                            MessageCreatedAt = m.Create,
                            PinnedByUserId = p.UserId,
                            PinnedByUserName = pinnedUser.NickName,
                            PinTime = p.Create
                        };

            var pinnedMessages = await query.OrderBy(p => p.PinTime).ToListAsync();

            return new(pinnedMessages);
        }
    }
}
