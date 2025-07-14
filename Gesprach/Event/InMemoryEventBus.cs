
namespace Gesprach.Event
{
    public class InMemoryEventBus : IEventBus
    {
        private readonly IServiceProvider _serviceProvider;
        public InMemoryEventBus(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;

        }
        public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken token = default) where TEvent : IEvent
        {
            using var scope = _serviceProvider.CreateScope(); // ✅ 建立新的 DI 範圍
            var handlers = scope.ServiceProvider.GetServices<IEventHandler<TEvent>>();

            foreach (var handler in handlers)
            {
                // ✅ Fire-and-forget，避免阻塞觸發點（如 WebSocket upgrade）
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await handler.HandleAsync(@event, token);
                    }
                    catch (Exception ex)
                    {
                        // 🔐 避免異常往外冒泡，影響主流程
                        Console.Error.WriteLine($"事件處理失敗：{ex}");
                    }
                }, token);
            }
        }

    }
}
