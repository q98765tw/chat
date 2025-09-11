using Foundatio.Messaging;
using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
//using Gesprach.Event;
//using Gesprach.Event.Models;
using Gesprach.Services.Contacts;
using Gesprach.Services.Room;
using Gesprach.WebSockets.EventHandler;
using Gesprach.WebSockets.WsModels;
using Gesprach.WebSockets.WsServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;

namespace Gesprach.WebSockets
{
    public class WebSocketHandler
    {
        private readonly WebSocketConnectionManager _manager;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        //private readonly IEventBus _eventBus;
        private readonly IWebSocketResponseSender _responseSender;
        private readonly RealtimeEventHandler _handler;
        private readonly ILogger<WebSocketHandler> _logger;
        public WebSocketHandler(WebSocketConnectionManager manager,
            RealtimeEventHandler handler,
            //IEventBus eventBus,
            IServiceScopeFactory serviceScopeFactory,
            IWebSocketResponseSender responseSender,
            ILogger<WebSocketHandler> logger)
        {
            _manager = manager;
            _handler = handler;
            //_eventBus = eventBus;
            _serviceScopeFactory = serviceScopeFactory;
            _responseSender = responseSender;
            _logger = logger;
        }

        public virtual async Task OnConnected(WebSocketPack pack)
        {
            if (!_manager.AddWebSocket(pack))
            {
                _logger.LogError($"加入 Socket 失敗, UserId: {pack.UserId}, ConnectionId: {pack.ConnectionId}");

                await OnDisconnected(pack);
                return;
            }

            //// 直接呼叫，事件總線內部已經有做背景處理與 try-catch
            //await _eventBus.PublishAsync(new KickByNewConnectionEvent
            //{
            //    NewConnectionId = pack.ConnectionId,
            //    UserId = pack.UserId,
            //    Platform = pack.Platform
            //});

            await _handler.KickByNewConnection(
                new KickByNewConnectionEvent
                {
                    NewConnectionId = pack.ConnectionId,
                    UserId = pack.UserId,
                    platform = pack.Platform
                },pack.CancellationToken)
                .ConfigureAwait(false);

            return;
        }


        public virtual async Task OnDisconnected(WebSocketPack pack)
        {
            pack.Cancel();

            await _manager.RemoveConnection(pack.ConnectionId,"無法加入連線")
                .ConfigureAwait(false);

        }

        public async Task ReceiveLoopAndAutoRelease(WebSocketPack pack)
        {
            WebSocket socket = pack.WebSocket;

            while (socket.State == WebSocketState.Open)
            {
                try
                {
                    ArraySegment<byte> buffer = new(new byte[1024 * 4]);
                    string serializedMessage = null;
                    WebSocketReceiveResult result = null;

                    using (MemoryStream ms = new())
                    {
                        do
                        {
                            result = await socket.ReceiveAsync(buffer, pack.CancellationToken).ConfigureAwait(false);
                            ms.Write(buffer.Array, buffer.Offset, result.Count);
                        }
                        while (!result.EndOfMessage);

                        ms.Seek(0, SeekOrigin.Begin);

                        using StreamReader reader = new(ms, Encoding.UTF8);

                        serializedMessage = await reader.ReadToEndAsync().ConfigureAwait(false);
                    }

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        WebSocketRequest? request;
                        try
                        {
                            request = JsonConvert.DeserializeObject<WebSocketRequest>(serializedMessage);
                        }
                        catch (JsonException ex)
                        {
                            await _responseSender.SendErrorAsync(socket, "Invalid JSON format", null);
                            continue;
                        }
                        catch (Exception ex)
                        {
                            await _responseSender.SendErrorAsync(socket, "Unknown error while parsing request", null);
                            continue;
                        }

                        await ReceiveAsync(pack, request).ConfigureAwait(false);

                        continue;
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        try
                        {
                            await OnDisconnected(pack);
                        }
                        catch (WebSocketException)
                        {
                            throw; //let's not swallow any exception for now
                        }

                        return;
                    }
                }
                catch (WebSocketException ex)
                {
                    if (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely)
                    {
                        socket.Abort();
                    }

                    await OnDisconnected(pack);
                }
                catch (TaskCanceledException cancelEx)
                {
                    await OnDisconnected(pack);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"websocket close by error: {ex.Message}");

                    await OnDisconnected(pack);
                }
            }
        }
        public virtual async Task ReceiveAsync(WebSocketPack pack, WebSocketRequest request)
        {
            var socket = pack.WebSocket;

            if (request.Type == WebSocketTypeEnum.ping)
            {
                Console.WriteLine($"收到 ping from {pack.UserId}");
                pack.LastHeartbeat = DateTime.UtcNow;
                await _responseSender.SendResponseAsync(socket, "pong", request.WebSocketId, request.Type);
                return;
            }

            if (request.Type == WebSocketTypeEnum.pong)
            {
                pack.LastHeartbeat = DateTime.UtcNow;
                Console.WriteLine($"收到 pong from {pack.UserId}");
                return;
            }

            if (request.Type == WebSocketTypeEnum.Search_Account)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.SearchAccountAsync(
                        userId: pack.UserId,
                        account: request.Payload["account"]?.Value<string>(),
                        phone: request.Payload["phone"]?.Value<string>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Invite_friend_sent)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.SendFriendRequestAsync(
                        senderId: pack.UserId,
                        receiverId: request.Payload["receiverId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Invite_friend_accepted)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.AcceptFriendRequestAsync(
                        receiverUserId: pack.UserId,
                        senderUserId: request.Payload["senderUserId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Invite_friend_rejected)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.RejectFriendRequestAsync(
                        receiverUserId: pack.UserId,
                        senderUserId: request.Payload["senderUserId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Friend_removed)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.RemoveFriendAsync(
                        userIdA: pack.UserId,
                        userIdB: request.Payload["userIdB"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Blacklist_added)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.AddBlacklistAsync(
                        userId: pack.UserId,
                        blackUserId: request.Payload["blackUserId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Blacklist_removed)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();

                    List<int> blackUserIds;

                    try
                    {
                        var token = request.Payload["blackUserId"];
                        if (token.Type == JTokenType.Array)
                        {
                            blackUserIds = token.ToObject<List<int>>();
                        }
                        else
                        {
                            blackUserIds = new List<int> { token.Value<int>() };
                        }
                    }
                    catch (Exception)
                    {
                        return new ResponseModel(ResponseCode.BAD_PARAMS, "Invalid blackUserId format");
                    }

                    return await contactService.RemoveBlacklistAsync(pack.UserId, blackUserIds);
                });
            }

            if (request.Type == WebSocketTypeEnum.SyncConactHistory)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var contactService = scope.ServiceProvider.GetRequiredService<IContactService>();
                    return await contactService.SyncConactHistoryAsync(
                        userId: pack.UserId,
                        historyId: request.Payload["historyId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.SyncMessageHistory)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.SyncMessageHistoryAsync(
                        userId: pack.UserId,
                        historyId: request.Payload["historyId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Message_Added_Text)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    int roomId = request.Payload["roomId"].Value<int>();
                    string content = request.Payload["content"].Value<string>();
                    int? replyMessageId = request.Payload["replyMessageId"]?.Value<int>();
                    string uuid = request.Payload["uuid"].Value<string>();
                    return await messageService.SendMessageAsync(
                        userId: pack.UserId,
                        roomId: roomId,
                        content: content,
                        uuid: uuid,
                        replyMessageId: replyMessageId);
                });
            }

            //if (request.Type == WebSocketTypeEnum.Message_Added_File)
            //{
            //    await HandleRequestAsync(socket, request, async scope =>
            //    {
            //        var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();

            //        int roomId = request.Payload["roomId"].Value<int>();
            //        string fileName = request.Payload["fileName"].Value<string>();
            //        string fileType = request.Payload["fileType"].Value<string>();
            //        string fileContentBase64 = request.Payload["fileContent"].Value<string>();

            //        // 將 Base64 解碼成 byte[]
            //        byte[] fileBytes = Convert.FromBase64String(fileContentBase64);

            //        // 這邊可以儲存檔案或直接傳給 service 層
            //        return await messageService.SendMessageAsync(
            //            userId: pack.UserId,
            //            roomId: roomId,
            //            fileName: fileName,
            //            contentType: fileType,
            //            fileData: fileBytes);
            //    });
            //}

            //if (request.Type == WebSocketTypeEnum.Message_Reed_Anchor)
            //{ 
            //    await HandleRequestAsync(socket, request, async scope =>
            //    {
            //        var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();

            //        int roomId = request.Payload["roomId"].Value<int>();
            //        int messageId = request.Payload["messageId"].Value<int>();

            //        // 這邊可以儲存檔案或直接傳給 service 層
            //        return await messageService.MessageAnchorAsync(
            //            userId: pack.UserId,
            //            roomId: roomId,
            //            messageId: messageId
            //            );
            //    });
            //}

            if (request.Type == WebSocketTypeEnum.Message_Last_Chat)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.GetLastMessagesAsync(pack.UserId);
                });
            }

            //if (request.Type == WebSocketTypeEnum.Room_Pin_Updated)
            //{
            //    await HandleRequestAsync(socket, request, async scope =>
            //    {
            //        var roomService = scope.ServiceProvider.GetRequiredService<IRoomService>();
            //        await roomService.PinRoomUpdate(
            //            userId: pack.UserId,
            //            roomId: request.Payload["roomId"].Value<int>(),
            //            isPin: request.Payload["isPin"].Value<bool>());

            //        // 返回 null 不需要自動回覆
            //        return null;
            //    });
            //}

            if (request.Type == WebSocketTypeEnum.Single_MessageHistory)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.GetRoomMessageHistoryAsync(
                        userId: pack.UserId,
                        roomId: request.Payload["roomId"].Value<int>(),
                        historyId: request.Payload["historyId"].Value<int>());
                });
            }

            //if (request.Type == WebSocketTypeEnum.Message_Pinned)
            //{
            //    await HandleRequestAsync(socket, request, async scope =>
            //    {
            //        var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
            //        return await messageService.SetPinnedMessageAsync(
            //            userId: pack.UserId,
            //            roomId: request.Payload["roomId"].Value<int>(),
            //            messageId: request.Payload["messageId"].Value<int>(),
            //            isPinned: request.Payload["isPinned"].Value<bool>());
            //    });
            //}

            if (request.Type == WebSocketTypeEnum.SyncChatRoomBaseState)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.GetChatRoomBaseStateAsync(pack.UserId);
                });
            }

            if (request.Type == WebSocketTypeEnum.PersonalChatRoomCreate)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var roomService = scope.ServiceProvider.GetRequiredService<IRoomService>();
                    return await roomService.GetPrivateRoomIdAsync(
                        userId: pack.UserId,
                        otherUserId: request.Payload["otherUserId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Message_Withdrawn)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.WithdrawMessageAsync(
                        userId: pack.UserId,
                        messageId: request.Payload["messageId"].Value<int>());
                });
            }

            if (request.Type == WebSocketTypeEnum.Message_Deleted)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.DeleteMessageAsync(
                        userId: pack.UserId,
                        messageId: request.Payload["messageId"].Value<int>());
                });
            }

            //if (request.Type == WebSocketTypeEnum.DeleteRoomMessages)
            //{
            //    await HandleRequestAsync(socket, request, async scope =>
            //    {
            //        var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
            //        return await messageService.HideRoomForUserAsync(
            //            userId: pack.UserId,
            //            roomId: request.Payload["roomId"]?.Value<int>() ?? 0,
            //            webSocketId: request.WebSocketId
            //        );
            //    });
            //}

            if (request.Type == WebSocketTypeEnum.PinMessage_Announcement)
            {
                await HandleRequestAsync(socket, request, async scope =>
                {
                    var messageService = scope.ServiceProvider.GetRequiredService<IMessageService>();
                    return await messageService.SendPinnedAnnouncementAsync(
                        userId: pack.UserId,
                        roomId: request.Payload["roomId"].Value<int>(),
                        pinMessageId: request.Payload["pinMessageId"].Value<int>(),
                        uuid: request.Payload["uuid"].Value<string>(),
                        content: request.Payload["content"]?.Value<string>() ?? "");
                });
            }
        }

        private async Task HandleSafelyAsync(Func<Task> handler, WebSocket socket, string webSocketId, WebSocketTypeEnum type)
        {
            try
            {
                await handler();
            }
            catch (Exception ex)
            {
                await _responseSender.SendErrorAsync(socket, "Invalid request payload", webSocketId);
            }
        }
        private async Task HandleRequestAsync(
            WebSocket socket,
            WebSocketRequest request,
            Func<IServiceScope, Task<object?>> handler) // 允許回傳 null
        {
            // 檢查 Type 所需欄位
            if (WebSocketPayloadSchema.RequiredFields.TryGetValue(request.Type, out var requiredFields))
            {
                string? invalidField = requiredFields
                    .FirstOrDefault(field =>
                        !request.Payload.TryGetValue(field, out var value)
                        || value == null
                        || value.Type == JTokenType.Null);
                if (invalidField != null)
                {
                    await _responseSender.SendErrorAsync(socket, $"Missing required field: {invalidField}", request.WebSocketId);
                    return;
                }
            }

            await HandleSafelyAsync(async () =>
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var result = await handler(scope);

                // ✅ 若 handler 回傳 null，就不要回覆
                if (result != null)
                {
                    await _responseSender.SendResponseAsync(socket, result, request.WebSocketId, request.Type);
                }
            }, socket, request.WebSocketId, request.Type);
        }
    }
}
