using Gesprach.WebSockets;
using Gesprach.WebSockets.EventHandler;
using Gesprach.WebSockets.WsServices;

namespace Gesprach.Confrigurations
{
    public static class ConfigureWebSocket
    {
        public static IServiceCollection AddWebSocket(this IServiceCollection services)
        {
            services.AddSingleton<IWebSocketResponseSender, WebSocketResponseSender>();

            services.AddSingleton<WebSocketHandler>();
            services.AddSingleton<WebSocketConnectionManager>();
            services.AddSingleton<RealtimeEventHandler>();

            //services.AddHostedService<HeartbeatMonitorService>();
            //services.AddHostedService<PingService>();

            return services;
        }
    }
}
