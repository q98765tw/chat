namespace Gesprach.Event
{
    public interface IEventBus
    {
        Task PublishAsync<TEvent>(TEvent @event, CancellationToken token = default)
            where TEvent : IEvent;
    }

}
