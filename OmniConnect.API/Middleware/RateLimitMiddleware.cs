using Microsoft.AspNetCore.Http;
using OmniConnect.Core.Interfaces;
using System.Threading.Tasks;

namespace OmniConnect.API.Middleware
{
    public class RateLimitMiddleware
    {
        private readonly RequestDelegate _next;

        public RateLimitMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ITenantService tenantService, IRateLimitService rateLimitService)
        {
            var tenant = tenantService.CurrentTenant;
            
            // Only apply rate limiting if tenant is identified
            if (tenant != null)
            {
                var result = await rateLimitService.CheckRateLimitAsync(tenant.Id);

                // Add rate limit headers
                context.Response.Headers["X-RateLimit-Limit"] = result.Limit.ToString();
                context.Response.Headers["X-RateLimit-Remaining"] = result.Remaining.ToString();
                context.Response.Headers["X-RateLimit-Reset"] = result.ResetAt.ToString();

                if (!result.IsAllowed)
                {
                    context.Response.StatusCode = 429; // Too Many Requests
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"error\":\"Rate limit exceeded. Please try again later.\"}");
                    return;
                }
            }

            await _next(context);
        }
    }
}
