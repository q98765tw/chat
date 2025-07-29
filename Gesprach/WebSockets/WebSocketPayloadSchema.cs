using Gesprach.Common.Enums;

namespace Gesprach.WebSockets
{
    public static class WebSocketPayloadSchema
    {
        public static readonly Dictionary<WebSocketTypeEnum, string[]> RequiredFields = new()
        {
            { WebSocketTypeEnum.Search_Account, new[] { "account", "phone" } },
            { WebSocketTypeEnum.Invite_friend_sent, new[] { "receiverId" } },
            { WebSocketTypeEnum.Invite_friend_accepted, new[] { "SenderUserId" } },
            { WebSocketTypeEnum.Invite_friend_rejected, new[] { "SenderUserId" } },
            { WebSocketTypeEnum.Friend_removed, new[] { "userIdB" } },
            { WebSocketTypeEnum.Blacklist_added, new[] { "blackUserId" } },
            { WebSocketTypeEnum.Blacklist_removed, new[] { "blackUserId" } },
            { WebSocketTypeEnum.SyncConactHistory, new[] { "historyId" } },
            { WebSocketTypeEnum.SyncMessageHistory, new[] { "historyId" } },
            { WebSocketTypeEnum.Message_Added_Text, new[] { "roomId", "content" } },
            { WebSocketTypeEnum.Message_Added_File, new[] { "roomId", "fileName", "contentType", "fileData" } },
            { WebSocketTypeEnum.Message_Reed_Anchor, new[] {"roomId", "messageId" } }
        };
    }
}
