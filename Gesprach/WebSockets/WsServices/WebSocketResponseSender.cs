using Gesprach.Common.Enums;
using Gesprach.WebSockets.WsModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System.Net.WebSockets;
using System.Text;

namespace Gesprach.WebSockets.WsServices
{
    public class WebSocketResponseSender : IWebSocketResponseSender
    {
        private static readonly JsonSerializerSettings CamelCaseSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            DateTimeZoneHandling = DateTimeZoneHandling.Utc
        };

        public async Task SendResponseAsync<T>(WebSocket socket, T data, string websocketId, WebSocketTypeEnum type)
        {
            var response = new WebSocketResponse
            {
                WebSocketId = websocketId,
                Success = true,
                Data = JToken.FromObject(data, JsonSerializer.Create(CamelCaseSettings)),
                Type = type
            };

            var json = JsonConvert.SerializeObject(response, CamelCaseSettings);
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public async Task SendResponseAsync(WebSocket socket, string message, string websocketId, WebSocketTypeEnum type)
        {
            var response = new WebSocketResponse
            {
                WebSocketId = websocketId,
                Type = type,
                Success = true,
                Data = JToken.FromObject(new { message }, JsonSerializer.Create(CamelCaseSettings))
            };

            var json = JsonConvert.SerializeObject(response, CamelCaseSettings);
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public async Task SendErrorAsync(WebSocket socket, string errorMessage, string websocketId)
        {
            var response = new WebSocketResponse
            {
                WebSocketId = websocketId,
                Success = false,
                Error = errorMessage
            };

            var json = JsonConvert.SerializeObject(response, CamelCaseSettings);
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}
