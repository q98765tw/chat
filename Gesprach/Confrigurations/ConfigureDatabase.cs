using Gesprach.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using Serilog;

namespace Gesprach.Confrigurations
{
    public static class ConfigureDatabase
    {
        public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
        {
            MySqlConnectionStringBuilder dbConnStringBuilder = new(configuration.GetValue<string>("DB"));

            Log.Information($"Database [{nameof(GesprachDbContext)}] Server: '{dbConnStringBuilder.Server}'");

            dbConnStringBuilder.TreatTinyAsBoolean = false;

            ServerVersion serverVersion = null;

            services.AddDbContext<GesprachDbContext>(options =>
            {
                if (serverVersion == null)
                {
                    serverVersion = ServerVersion.AutoDetect(dbConnStringBuilder.ConnectionString);
                }

                options.UseMySql(dbConnStringBuilder.ConnectionString, serverVersion,
                    op =>
                    {
                        op.DefaultDataTypeMappings(m => m.WithClrBoolean(MySqlBooleanType.Bit1));
                        op.DefaultDataTypeMappings(m => m.WithClrDateTime(MySqlDateTimeType.Timestamp6));
                    });
            });

            if (configuration.GetValue<bool>("InitializeDatabase", false))
            {
                Log.Information($"InitializeDatabase is 'true', 若DB未建立則自動建立DB與TABLE");

                // 原本使用 Polly 捕捉錯誤並重試, 是想要讓 docker compose 的 MySQL 還沒準備好時自動重試
                // 但本地用 debug 模式執行, 例外發生時 Visual Studio 仍然會暫停並顯示錯誤訊息, 乾脆移除重試邏輯

                services.BuildServiceProvider().GetRequiredService<GesprachDbContext>()
                            .Database.EnsureCreated();
            }

            return services;
        }
    }
}
