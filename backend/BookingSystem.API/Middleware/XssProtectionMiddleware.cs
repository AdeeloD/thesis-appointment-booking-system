using Ganss.Xss;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BookingSystem.API.Middleware
{
    public class XssProtectionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly HtmlSanitizer _sanitizer;

        public XssProtectionMiddleware(RequestDelegate next)
        {
            _next = next;
            _sanitizer = new HtmlSanitizer();

            // Configure allowed tags and attributes
            _sanitizer.AllowedTags.Clear();
            _sanitizer.AllowedTags.Add("p");
            _sanitizer.AllowedTags.Add("br");
            _sanitizer.AllowedTags.Add("b");
            _sanitizer.AllowedTags.Add("i");
            _sanitizer.AllowedTags.Add("u");
            _sanitizer.AllowedTags.Add("em");
            _sanitizer.AllowedTags.Add("strong");
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Only sanitize POST, PUT, PATCH requests with JSON content
            if ((context.Request.Method == "POST" ||
                 context.Request.Method == "PUT" ||
                 context.Request.Method == "PATCH") &&
                context.Request.ContentType?.Contains("application/json") == true)
            {
                context.Request.EnableBuffering();

                var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
                context.Request.Body.Position = 0;

                if (!string.IsNullOrEmpty(body))
                {
                    try
                    {
                        var sanitizedBody = SanitizeJsonObject(body);
                        var sanitizedBytes = Encoding.UTF8.GetBytes(sanitizedBody);
                        context.Request.Body = new MemoryStream(sanitizedBytes);
                    }
                    catch
                    {
                        // If sanitization fails, continue with original body
                        context.Request.Body.Position = 0;
                    }
                }
            }

            await _next(context);
        }

        private string SanitizeJsonObject(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var sanitized = SanitizeElement(doc.RootElement);
                return JsonSerializer.Serialize(sanitized);
            }
            catch
            {
                return json;
            }
        }

        private object? SanitizeElement(JsonElement element, string? propertyName = null)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    var obj = new Dictionary<string, object?>();
                    foreach (var property in element.EnumerateObject())
                    {
                        obj[property.Name] = SanitizeElement(property.Value, property.Name);
                    }
                    return obj;

                case JsonValueKind.Array:
                    var array = new List<object?>();
                    foreach (var item in element.EnumerateArray())
                    {
                        array.Add(SanitizeElement(item, propertyName));
                    }
                    return array;

                case JsonValueKind.String:
                    var stringValue = element.GetString();
                    if (stringValue == null) return null;

                    
                    var skipSanitizationFields = new[]
                    {
                        "email", "customerEmail", "userEmail", "fromEmail",
                        "phone", "customerPhone", "companyPhone",
                        "website", "url",
                        "startTime", "endTime", "appointmentDate",
                        "taxNumber", "token", "refreshToken",
                        "password", "currentPassword", "newPassword" 
                    };

                    if (propertyName != null &&
                        skipSanitizationFields.Any(f =>
                            propertyName.Equals(f, StringComparison.OrdinalIgnoreCase)))
                    {
                        return stringValue; // Return unchanged
                    }

                    // Only sanitize user-generated content: name, description, notes, address
                    return _sanitizer.Sanitize(stringValue);

                case JsonValueKind.Number:
                    return element.GetDouble();

                case JsonValueKind.True:
                    return true;

                case JsonValueKind.False:
                    return false;

                case JsonValueKind.Null:
                    return null;

                default:
                    return null;
            }
        }
    }
}
