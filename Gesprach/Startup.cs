using Coravel;
using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Data.Persistence;
using Gesprach.Middlewares;
using Gesprach.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.FileProviders;
using Newtonsoft.Json;
using Serilog;
using System.Text;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Gesprach
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {

            services.AddHealthChecks();

            services.AddAuthService(Configuration);

            services.AddHttpContextAccessor();

            // CORS
            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy",
                    builder => builder
                    .AllowAnyMethod() // 允許任何 HTTP 方法（GET、POST、PUT 等）
                    .AllowAnyHeader() // 允許任何 HTTP 標頭
                    .SetIsOriginAllowed((host) => true) // 允許任何來源
                    .AllowCredentials()); // 允許跨域請求中攜帶認證資料（例如 Cookies 或 HTTP 認證）
            });

            services.AddControllers()
                .AddNewtonsoftJson(option =>
                {
                    option.SerializerSettings.DateTimeZoneHandling = DateTimeZoneHandling.Utc;
                    option.SerializerSettings.Converters.Add(new UnixTimestampDateTimeConvert());
                })
                .ConfigureApiBehaviorOptions(option =>
                {
                    // ModelState 驗證失敗時, 回傳自訂的錯誤訊息
                    option.SuppressModelStateInvalidFilter = false;
                    option.SuppressMapClientErrors = true;
                    option.InvalidModelStateResponseFactory = actionContext =>
                    {
                        string msg = null;

                        if (actionContext.ModelState.ErrorCount > 0)
                        {
                            msg = actionContext.ModelState
                                .FirstOrDefault(o => o.Value.ValidationState == ModelValidationState.Invalid).Key ?? string.Empty;
                        }

                        // 200 ok
                        return new JsonResult(new { code = ResponseCode.BAD_PARAMS, msg });
                    };
                });

            services.AddCustomSwaggerGen();

            services.AddDatabase(Configuration);

            services.AddCoreServices();

            services.AddWebSocket();

            services.AddEventBus();

            services.AddBackgroundTask();

        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILogger<Startup> logger)
        {
            app.Map("/ws-md", appBuilder =>
            {
                appBuilder.Run(async context =>
                {
                    var env = appBuilder.ApplicationServices.GetRequiredService<IWebHostEnvironment>();

                    // 讀取 Markdown 檔
                    var mdPath = Path.Combine(env.WebRootPath, "docs", "ws.md");
                    var mdContent = await File.ReadAllTextAsync(mdPath, Encoding.UTF8);

                    // 轉換 Markdown → HTML
                    var htmlBody = Markdig.Markdown.ToHtml(mdContent);

                    // 套用 HTML 模板
                    var templatePath = Path.Combine(env.WebRootPath, "template", "wsdoc.html");
                    var template = await File.ReadAllTextAsync(templatePath, Encoding.UTF8);
                    var finalHtml = template.Replace("##DOCSBODY##", htmlBody);

                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.WriteAsync(finalHtml, Encoding.UTF8);
                });
            });

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint($"/swagger/{SwaggerConst.GesprachDocs}/swagger.json",
                        ".WebApi v1");
                    options.SwaggerEndpoint($"/swagger/{SwaggerConst.APP}/swagger.json",
                        ".WebApi v1_APP");
                });
            }

            app.UseRouting();

            app.UseCors("CorsPolicy");

            app.UseHealthChecks("/health");

            app.UseStaticFiles();

            app.UseSerilogRequestLogging();

            app.UseWebSockets();
            app.UseMiddleware<GlobalErrorHandler>();
            app.UseMiddleware<WebSocketMiddleware>();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseMiddleware<AdminStateChecker>();
            // 確保 wwwroot 存在
            var wwwrootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            if (!Directory.Exists(wwwrootPath))
            {
                Directory.CreateDirectory(wwwrootPath);
            }

            // 啟用靜態文件存取
            app.UseStaticFiles();

            // 限制只有 /uploads 目錄可公開
            var uploadsPath = Path.Combine(wwwrootPath, "uploads");
            if (!Directory.Exists(uploadsPath))
            {
                Directory.CreateDirectory(uploadsPath);
            }

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(uploadsPath),
                RequestPath = "/uploads",
                ServeUnknownFileTypes = true
            });

            InitializeDatabase(app, logger);

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
            BackgroundJobs(app);
        }
        private static void BackgroundJobs(IApplicationBuilder app)
        {
            app.ApplicationServices.UseScheduler(scheduler =>
            {
                scheduler.Schedule<ClearExpiredDataTask>()
                    .Cron("0 0 * * *")
                    .Zoned(TimeZoneInfo.Local)
                    .PreventOverlapping(nameof(ClearExpiredDataTask));

            }).LogScheduledTaskProgress();
        }
        //初始化資料庫 之後再加
        private void InitializeDatabase(IApplicationBuilder app, ILogger logger)
        {
            using (var scope = app.ApplicationServices.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<GesprachDbContext>();
                try
                {
                    // 初始化資料庫 (種子資料)
                    GesprachDbContext.SeedAsync(dbContext, logger).Wait();
                    logger.LogInformation("Database initialization completed.");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while initializing the database.");
                    throw;
                }
            }
        }
    }
}
