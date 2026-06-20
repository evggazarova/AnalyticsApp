using Microsoft.Extensions.Options;
using SalesAnalyticsApp.Models;

namespace SalesAnalyticsApp.Middleware
{
    public class PortalHeaderMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IOptions<AppSettings> _settings;

        public PortalHeaderMiddleware(RequestDelegate next, IOptions<AppSettings> settings)
        {
            _next = next;
            _settings = settings;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            
            context.Response.Headers.TryAdd("X-App-Name", _settings.Value.AppName);
            context.Response.Headers.TryAdd("X-Version", _settings.Value.Version);
            
            await _next(context);
        }
    }
}