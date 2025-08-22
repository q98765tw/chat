using Gesprach.Common;
using Gesprach.Data.Persistence;
using Gesprach.Services.Room;
using Microsoft.AspNetCore.DataProtection;
using System.Reflection;

namespace Gesprach.Confrigurations
{
    public static class ConfigureCoreService
    {
        public static IServiceCollection AddCoreServices(this IServiceCollection services, Assembly assembly = null)
        {
            services.AddDataProtection()
                .SetApplicationName("HuaPeng.WebApi")
                //.PersistKeysToFileSystem(new DirectoryInfo(@"./Auth/dataprotection-persistkeys"))
                .PersistKeysToDbContext<GesprachDbContext>()
                .AddKeyManagementOptions(options =>
                {
                    options.NewKeyLifetime = new TimeSpan(365 * 3, 0, 0, 0);
                    options.AutoGenerateKeys = true;
                });

            //自動偵測Service 去Scoped
            Assembly ass = assembly ?? Assembly.GetExecutingAssembly();
            foreach (Type type in ass.GetExportedTypes())
            {
                if (type.Name.EndsWith("Service") && !type.IsAbstract && !type.IsInterface)
                {
                    // 嘗試找到對應的介面，例如 ICustomerService -> CustomerService
                    var interfaceType = type.GetInterfaces().FirstOrDefault(i => i.Name == $"I{type.Name}");
                    if (interfaceType != null)
                    {
                        services.AddScoped(interfaceType, type);
                    }
                    else
                    {
                        services.AddScoped(type);
                    }
                }
            }

            // Common
            services.AddSingleton<IpAddressHelper>();
            services.AddSingleton<FileFormatCheckHelper>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<IRoomService, RoomService>();
            //services.AddScoped<FileService>();
            //// 後台
            //services.AddScoped<AdminService>();
            //services.AddScoped<TokenService>();
            ////services.AddScoped<RoleService>();
            ////services.AddScoped<SupplierService>();
            ////services.AddScoped<MaterialService>();
            //services.AddScoped<CustomerInformationService>();
            //services.AddScoped<CustomerStockService>();
            //services.AddScoped<CustomerShipService>();
            //// 前台
            //services.AddScoped<UserService>();
            //services.AddScoped<StockService>();
            //services.AddScoped<ShipService>();
            return services;
        }
    }
}
