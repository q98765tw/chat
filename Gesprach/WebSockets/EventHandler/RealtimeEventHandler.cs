using Gesprach.Common.Enums;
using Gesprach.WebSockets.WsModels;
using Gesprach.WebSockets.WsServices;
using System.Reflection.Metadata;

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
            pack.Cancel();
            await _manager.RemoveConnection(pack.ConnectionId, "newest connection");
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
                    message = data.Content,
                    create = data.Create,
                    files = data.Files.Select(f => new
                    {
                        messageId = f.MessageId,
                        fileName = f.FileName,
                        fileUrl = f.FileUrl,
                        type = f.Type,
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
                data.HistoryId,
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
    }
}
