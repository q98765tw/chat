using Gesprach.Common.Enums;
using Newtonsoft.Json.Linq;

namespace Gesprach.WebSockets.WsModels
{
    public class WebSocketResponse
    {
        public string WebSocketId { get; set; }
        public WebSocketTypeEnum Type { get; set; }
        public bool Success { get; set; }
        public JToken Data { get; set; }
        public string Error { get; set; }
    }
}
