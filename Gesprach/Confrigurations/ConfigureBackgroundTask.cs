using Coravel;
using Gesprach.Tasks;

namespace Gesprach.Confrigurations
{
    public static class ConfigureConfigureBackgroundTask
    {
        public static IServiceCollection AddBackgroundTask(this IServiceCollection services)
        {
            services.AddScheduler();
            services.AddScoped<ClearExpiredDataTask>();

            return services;
        }
    }
}
