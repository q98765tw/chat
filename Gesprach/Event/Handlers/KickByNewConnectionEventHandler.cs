using Gesprach.Event.Models;
using Gesprach.WebSockets;

namespace Gesprach.Event.Handlers
{
    // KickByNewConnectionEventHandler.cs
    public class KickByNewConnectionEventHandler : IEventHandler<KickByNewConnectionEvent>
    {
        private readonly WebSocketConnectionManager _manager;

        public KickByNewConnectionEventHandler(WebSocketConnectionManager manager)
        {
            _manager = manager;
        }

        public async Task HandleAsync(KickByNewConnectionEvent data, CancellationToken token)
        {
            var packs = _manager.GetAllConnections()
                .Where(o => o.ConnectionId != data.NewConnectionId &&
                            o.UserId == data.UserId &&
                            o.Platform == data.Platform);

            List<Task> tasks = new();

            foreach (var pack in packs)
            {
                tasks.Add(_manager.RemoveConnection(pack.ConnectionId, "newest connection"));
                pack.Cancel();
            }

            await Task.WhenAll(tasks);
        }
    }
}
