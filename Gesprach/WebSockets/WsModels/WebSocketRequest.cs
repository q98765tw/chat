using Gesprach.Common.Enums;
using Newtonsoft.Json.Linq;

namespace Gesprach.WebSockets.WsModels
{
    public class WebSocketRequest
    {
        /// <summary>
        /// WS ID
        /// </summary>
        public string WebSocketId { get; set; }
        /// <summary>
        /// 行為
        /// </summary>
        public WebSocketTypeEnum Type { get; set; }
        /// <summary>
        /// 資料內容
        /// </summary>
        public JObject Payload { get; set; }
    }
}
