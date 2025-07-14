using Gesprach.Common.ViewModels;
using Newtonsoft.Json;
using System.Net.Mime;

namespace Gesprach.Middlewares
{
    public class GlobalErrorHandler
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalErrorHandler> _logger;

        public GlobalErrorHandler(RequestDelegate next, ILogger<GlobalErrorHandler> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"handle error: {ex.Message}, url: {context.Request.Path}");

                await HandleExceptionAsync(context, ex);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            if (context.WebSockets.IsWebSocketRequest)
            {
                // WebSocket 錯誤不可寫 response
                return;
            }
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = MediaTypeNames.Application.Json;

            var responseModel = new ResponseModel(ResponseCode.ERROR, ex.ToString());
            await context.Response.WriteAsync(JsonConvert.SerializeObject(responseModel));
        }
    }
}
