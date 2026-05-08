using System.Diagnostics;
using System.Security.Claims;

namespace WarrancyBackend.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var sw = Stopwatch.StartNew();
            await _next(context);
            sw.Stop();

            var userId = context.User.FindFirst("sub")?.Value
                      ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? "anonymous";

            var status = context.Response.StatusCode;
            var method = context.Request.Method;
            var path   = context.Request.Path.Value ?? "/";

            if (status >= 500)
                _logger.LogError("[Request] {Method} {Path} → {Status} ({Ms}ms) [user:{UserId}]", method, path, status, sw.ElapsedMilliseconds, userId);
            else if (status >= 400)
                _logger.LogWarning("[Request] {Method} {Path} → {Status} ({Ms}ms) [user:{UserId}]", method, path, status, sw.ElapsedMilliseconds, userId);
            else
                _logger.LogInformation("[Request] {Method} {Path} → {Status} ({Ms}ms) [user:{UserId}]", method, path, status, sw.ElapsedMilliseconds, userId);
        }
    }

    public static class RequestLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
            => app.UseMiddleware<RequestLoggingMiddleware>();
    }
}
