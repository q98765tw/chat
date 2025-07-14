using Gesprach.Common.Enums;
using System.Net.WebSockets;

namespace Gesprach.WebSockets.WsServices
{
    public interface IWebSocketResponseSender
    {
        Task SendResponseAsync<T>(WebSocket socket, T json, string websocketId, WebSocketTypeEnum type);
        Task SendResponseAsync(WebSocket socket, string message, string websocketId, WebSocketTypeEnum type);
        Task SendErrorAsync(WebSocket socket, string errorMessage, string websocketId);
    }

}
