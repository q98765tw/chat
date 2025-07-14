using Gesprach.Event;

namespace Gesprach.Confrigurations
{
    public static class ConfigureEventBus
    {
        public static IServiceCollection AddEventBus(this IServiceCollection services)
        {


            //services.AddSingleton<IEventBus, InMemoryEventBus>();

            //// 掃描並註冊所有 IEventHandler<T>
            //services.Scan(scan => scan
            //    .FromAssemblyOf<IEventHandler<IEvent>>() // 可指定事件處理器所在專案
            //    .AddClasses(c => c.AssignableTo(typeof(IEventHandler<>)))
            //    .AsImplementedInterfaces()
            //    .WithScopedLifetime());

            //先不要用 需要再說
            return services;
        }
    }
}
