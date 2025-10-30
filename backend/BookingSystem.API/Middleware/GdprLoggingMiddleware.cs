using BookingSystem.API.Services;
using System.Security.Claims;

namespace BookingSystem.API.Middleware
{
    public class GdprLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GdprLoggingMiddleware> _logger;

        public GdprLoggingMiddleware(RequestDelegate next, ILogger<GdprLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IGdprService gdprService)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var path = context.Request.Path.Value?.ToLower();
                var method = context.Request.Method;

                if (!string.IsNullOrEmpty(userId) && ShouldLogRequest(path, method))
                {
                    var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "";
                    var userAgent = context.Request.Headers["User-Agent"].ToString();

                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            var action = MapHttpMethodToAction(method);
                            var dataType = ExtractDataType(path);
                            var details = $"{method} {path}";

                            await gdprService.LogDataProcessingAsync(
                                userId,
                                action,
                                dataType,
                                details,
                                ipAddress,
                                userAgent
                            );
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Failed to log GDPR data processing for user {UserId}", userId);
                        }
                    });
                }
            }

            await _next(context);
        }

        private bool ShouldLogRequest(string? path, string method)
        {
            if (string.IsNullOrEmpty(path)) return false;

            var sensitiveEndpoints = new[]
            {
                "/api/auth/",
                "/api/service-providers/",
                "/api/services/",
                "/api/bookings/",
                "/api/guest/",
                "/api/admin/users/",
                "/api/gdpr/"
            };

            if (method == "GET")
            {
                return path.Contains("/api/gdpr/");
            }

            return sensitiveEndpoints.Any(endpoint => path.Contains(endpoint));
        }

        private string MapHttpMethodToAction(string method)
        {
            return method switch
            {
                "POST" => "CREATE",
                "PUT" => "UPDATE",
                "PATCH" => "UPDATE",
                "DELETE" => "DELETE",
                "GET" => "READ",
                _ => "UNKNOWN"
            };
        }

        private string ExtractDataType(string? path)
        {
            if (string.IsNullOrEmpty(path)) return "Unknown";

            if (path.Contains("/auth/")) return "Authentication";
            if (path.Contains("/service-providers/")) return "ServiceProvider";
            if (path.Contains("/services/")) return "Service";
            if (path.Contains("/bookings/") || path.Contains("/guest/")) return "Booking";
            if (path.Contains("/users/")) return "Profile";
            if (path.Contains("/gdpr/")) return "GDPR";

            return "Unknown";
        }
    }
}
