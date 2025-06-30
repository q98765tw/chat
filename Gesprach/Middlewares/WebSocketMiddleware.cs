using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Dtos.Request;
using Gesprach.Services;
using Gesprach.WebSockets;
using Gesprach.WebSockets.WsModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IdentityModel.Tokens.Jwt;
using System.Net.WebSockets;
using System.Reflection.Metadata;
using System.Security.Claims;
using System.Text;

namespace Gesprach.Middlewares
{
    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly WebSocketConnectionManager _manager;
        private readonly WebSocketHandler _handler;
        private readonly IConfiguration _config;
        public WebSocketMiddleware(RequestDelegate next, 
            WebSocketConnectionManager manager,
            IConfiguration config,
            WebSocketHandler webSocketHandler)
        {
            _next = next;
            _manager = manager;
            _config = config;
            _handler = webSocketHandler;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path != "/ws")
            {
                await _next(context);
                return;
            }
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("WebSocket request expected.");
                return;
            }
            string token = context.Request.Query["token"];
            if (string.IsNullOrWhiteSpace(token))
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Missing token.");
                return;
            }

            // 解析 JWT token
            var handler = new JwtSecurityTokenHandler();
            ClaimsPrincipal principal;

            try
            {
                principal = handler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidIssuer = _config["Jwt:Issuer"],
                    ValidAudience = _config["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"])),
                    ClockSkew = TimeSpan.Zero
                }, out _);
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Invalid or expired token.");
                return;
            }

            // 從 JWT 抓資料
            int userId = int.Parse(principal.FindFirst(AuthConstants.Claim.UserId)?.Value ?? "0");
            Guid userGuid = Guid.Parse(principal.FindFirst(AuthConstants.Claim.UserGuid)?.Value ?? Guid.Empty.ToString());
            string platformStr = principal.FindFirst(AuthConstants.Claim.UserPlatform)?.Value ?? "unknown";

            if (!Enum.TryParse<UserPlatform>(platformStr, ignoreCase: true, out var platformEnum))
            {
                platformEnum = UserPlatform.unknown;
            }

            // 組成連線資訊
            var socket = await context.WebSockets.AcceptWebSocketAsync();
            var connectionId = Guid.NewGuid().ToString();

            var pack = new WebSocketPack(userId, userGuid, platformEnum, token)
            {
                ConnectionId = connectionId,
                WebSocket = socket
            };
            // 建立連線
            await _handler.OnConnected(pack).ConfigureAwait(false);
            // 處理後續訊息
            await _handler.ReceiveLoopAndAutoRelease(pack);
        }
    }
}
