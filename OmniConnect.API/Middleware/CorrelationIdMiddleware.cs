using Microsoft.AspNetCore.Http;
using System;
using System.Threading.Tasks;

namespace OmniConnect.API.Middleware
{
    public class CorrelationIdMiddleware
    {
        private const string CorrelationIdHeader = "X-Correlation-ID";
        private readonly RequestDelegate _next;

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var correlationId = GetOrCreateCorrelationId(context);
            
            // Add to response headers
            context.Response.Headers[CorrelationIdHeader] = correlationId;
            
            // Add to HttpContext items for logging
            context.Items["CorrelationId"] = correlationId;
            
            await _next(context);
        }

        private string GetOrCreateCorrelationId(HttpContext context)
        {
            // Check if client provided correlation ID
            if (context.Request.Headers.TryGetValue(CorrelationIdHeader, out var correlationId) 
                && !string.IsNullOrEmpty(correlationId))
            {
                return correlationId.ToString();
            }

            // Generate new correlation ID
            return Guid.NewGuid().ToString("N");
        }
    }
}
