using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.WebSockets.WsModels;
using Gesprach.WebSockets.WsModels.Message;
using Gesprach.WebSockets.WsServices;
using Newtonsoft.Json;
using System.Net.WebSockets;
using System.Reflection.Metadata;
using System.Text;
using static Gesprach.Common.Enums.MessageEnum;

namespace Gesprach.WebSockets.EventHandler
{
    /// <summary>
    /// WebSocket 處理和斷開連線
    /// </summary>
    public class RealtimeEventHandler
    {
        private readonly IWebSocketResponseSender  _responseSender;
        private readonly WebSocketConnectionManager _manager;
        public RealtimeEventHandler(
            IWebSocketResponseSender responseSender,
            WebSocketConnectionManager manager
            )
        {
            _responseSender = responseSender;
            _manager = manager;
        }
        public async Task KickByNewConnection(KickByNewConnectionEvent data, CancellationToken token)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => o.ConnectionId != data.NewConnectionId && 
                o.UserId == data.UserId && o.Platform == data.platform);

            List<Task> tasks = new();

            foreach (var pack in packs)
            {
                tasks.Add(KickOldConnectionAsync(pack));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "KickByNewConnection 發生錯誤");
            }
        }

        private async Task KickOldConnectionAsync(WebSocketPack pack)
        {
            try
            {
                // 先發送被踢除通知
                await _responseSender.SendResponseAsync(
                    pack.WebSocket, 
                    new { 
                        reason = "login_elsewhere",
                        message = "Your account has been logged in elsewhere",
                        timestamp = DateTimeHelper.PrunedUtcNow()
                    }, 
                    "connection_kicked", 
                    WebSocketTypeEnum.Connection_Kicked
                );
            
                // 給一點時間讓訊息發送完成
                await Task.Delay(100);
            }
            catch (Exception ex)
            {
                //_logger.LogWarning(ex, "發送踢除通知失敗，ConnectionId: {ConnectionId}", pack.ConnectionId);
            }
            finally
            {
                // 無論通知是否成功都要執行踢除
                pack.Cancel();
                await _manager.RemoveConnection(pack.ConnectionId, "newest connection");
            }
        }

        public async Task MessageSendAsync(MessageSendEvent data)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => data.TargetUserIds.Contains(o.UserId));

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(pack.WebSocket, new
                {
                    roomId = data.RoomId,
                    userId = data.UserId,
                    messageId = data.MessageId,
                    bundleMessageId = data.BundleMessageId,
                    replyMessageId = data.ReplyMessageId,
                    message = data.Content,
                    uuid = data.Uuid,
                    create = data.Create,
                    files = data.Files.Select(f => new
                    {
                        messageId = f.MessageId,
                        fileName = f.FileName,
                        fileUrl = f.FileUrl,
                        order = f.Order
                    }).ToList()
                }, $"{data.UserId}_{new DateTimeOffset(data.Create).ToUnixTimeMilliseconds()}", data.MessageType));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "MessageSendAsync 發送訊息失敗");
            }
        }

        // 已讀錨點事件處理
        public async Task MessageAnchorAsync(MessageAnchorSendEvent data)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => data.TargetUserIds.Contains(o.UserId));
            List<Task> tasks = new();
            var anchorData = new
            {
                data.RoomId,
                data.UserId,
                data.MessageAnchorId
            };
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(pack.WebSocket, anchorData, "message-anchor", Common.Enums.WebSocketTypeEnum.Message_Reed_Anchor));
            }
            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "KickByUserId 發生錯誤");
            }
        }

        // 新增好友邀請事件處理
        public async Task NewFriendInviteAsync(NewFriendInviteEvent data)
        {
            await SendNotificationToUserAsync(
                data.ReceiverId,
                data,
                WebSocketTypeEnum.Friend_invite_received
            );
        }

        // 好友同意事件處理
        public async Task FriendInviteAcceptedAsync(FriendInviteAcceptedEvent data)
        {
            await SendNotificationToUserAsync(
                data.ReceiverId,
                data,
                WebSocketTypeEnum.Friend_invite_accepted
            );
        }

        // 共用的發送邏輯
        private async Task SendNotificationToUserAsync<T>(int userId, T data, WebSocketTypeEnum type)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => o.UserId == userId);

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(
                    pack.WebSocket,
                    data,
                    pack.ConnectionId,
                    type
                ));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "SendNotificationToUserAsync 發生錯誤: {Type}", type);
            }
        }

        // 好友資訊更新事件處理
        public async Task FriendInfoUpdatedAsync(FriendInfoUpdatedEvent data)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => data.TargetUserIds.Contains(o.UserId));

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(pack.WebSocket, new
                {
                    userId = data.UserId,
                    avatar = data.Avatar,
                    nickname = data.Nickname,
                    updateTime = data.UpdateTime
                }, "friend-info-updated", WebSocketTypeEnum.Friend_Info_Updated));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "FriendInfoUpdatedAsync 發送訊息失敗");
            }
        }

        /// <summary>
        /// 通知自己聊天室置頂
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="payload"></param>
        /// <param name="eventKey"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public async Task SendToUserAsync(int userId, object payload, string eventKey, WebSocketTypeEnum type)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => o.UserId == userId);

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(
                    pack.WebSocket,
                    payload,
                    eventKey,
                    type
                ));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "SendToUserAsync 發送訊息失敗 UserId:{UserId}", userId);
            }
        }

        public async Task PinnedMessageNotifyAsync(int roomId, int userId, int messageId, bool isPinned, List<int> targetUserIds, MessageType type, string content)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => targetUserIds.Contains(o.UserId));

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(
                    pack.WebSocket,
                    new
                    {
                        roomId = roomId,
                        userId = userId,
                        messageId = messageId,
                        isPinned = isPinned,
                        type = type,
                        content = content,
                        create = DateTimeHelper.PrunedUtcNow()
                    },
                    $"pinned_{messageId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    WebSocketTypeEnum.Message_Pinned
                ));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "PinnedMessageNotifyAsync 發送置頂通知失敗 RoomId:{RoomId}, MessageId:{MessageId}", roomId, messageId);
            }
        }

        public async Task AnnouncementMessageNotifyAsync(int roomId, int userId, int messageId, int pinnedMessageId, List<int> targetUserIds, MessageType type, string content, string uuid)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => targetUserIds.Contains(o.UserId));
            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(
                    pack.WebSocket,
                    new
                    {
                        roomId = roomId,
                        userId = userId,
                        messageId = messageId,
                        pinnedMessageId = pinnedMessageId,
                        type = type,
                        content = content,
                        uuid = uuid,
                        create = DateTimeHelper.PrunedUtcNow()
                    },
                    $"announcement_{messageId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    WebSocketTypeEnum.PinMessage_Announcement
                ));
            }
            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "AnnouncementMessageNotifyAsync 發送公告通知失敗 RoomId:{RoomId}, MessageId:{MessageId}", roomId, messageId);
            }
        }

        /// <summary>
        /// 推送聊天室未讀數更新通知 - 支持每個用戶不同未讀數
        /// </summary>
        /// <param name="roomId">房間ID</param>
        /// <param name="userUnreadCounts">用戶ID和對應未讀數的字典</param>
        public async Task ChatRoomUnreadUpdateNotifyAsync(int roomId, Dictionary<int, int> userUnreadCounts)
        {
            if (!userUnreadCounts?.Any() == true) return;

            var tasks = new List<Task>();

            foreach (var kvp in userUnreadCounts)
            {
                int userId = kvp.Key;
                int unreadCount = kvp.Value;

                var packs = _manager.GetAllConnections()
                    .Where(o => o.UserId == userId);

                foreach (var pack in packs)
                {
                    tasks.Add(_responseSender.SendResponseAsync(pack.WebSocket, new
                    {
                        roomId = roomId,
                        unread = unreadCount,
                        create = DateTimeHelper.PrunedUtcNow()
                    },
                    $"chatroom_unread_{roomId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    WebSocketTypeEnum.Unread_Count_Changed));
                }
            }

            if (tasks.Any())
            {
                try
                {
                    await Task.WhenAll(tasks);
                }
                catch (Exception ex)
                {
                    //_logger.LogError(ex, "ChatRoomUnreadUpdateNotifyAsync 發送未讀更新通知失敗 RoomId:{RoomId}", roomId);
                }
            }
        }

        /// <summary>
        /// 撤回訊息通知 - 發送給所有房間成員
        /// </summary>
        public async Task MessageWithdrawnNotifyAsync(MessageWithdrawnEvent data)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => data.TargetUserIds.Contains(o.UserId));

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(pack.WebSocket, new
                {
                    roomId = data.RoomId,
                    messageId = data.MessageId,
                    userId = data.UserId,
                    withdrawTime = data.WithdrawTime
                },
                $"message_withdrawn_{data.MessageId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                WebSocketTypeEnum.Message_Withdrawn));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "MessageWithdrawnNotifyAsync 發送撤回通知失敗");
            }
        }

        /// <summary>
        /// 刪除訊息通知 - 只發送給刪除者
        /// </summary>
        public async Task MessageDeletedNotifyAsync(MessageDeletedEvent data)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => o.UserId == data.UserId);

            List<Task> tasks = new();
            foreach (var pack in packs)
            {
                tasks.Add(_responseSender.SendResponseAsync(pack.WebSocket, new
                {
                    roomId = data.RoomId,
                    messageId = data.MessageId,
                    deleteTime = data.DeleteTime
                },
                $"message_deleted_{data.MessageId}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                WebSocketTypeEnum.Message_Deleted));
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "MessageDeletedNotifyAsync 發送刪除通知失敗");
            }
        }
    }
}
