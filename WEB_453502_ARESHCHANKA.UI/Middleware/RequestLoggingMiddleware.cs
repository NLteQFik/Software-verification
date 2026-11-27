using Microsoft.AspNetCore.Http;

namespace WEB_453502_ARESHCHANKA.UI.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            await _next(context);

            if (context.Response.StatusCode < 200 || context.Response.StatusCode >= 300)
            {
                var url = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";

                _logger.LogInformation(
                    "---> request {Url} returns {StatusCode}",
                    url,
                    context.Response.StatusCode);
            }
        }
    }
}
