using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OmniConnect.Core.Interfaces;
using OmniConnect.Infrastructure.Data;
using System.Threading.Tasks;

namespace OmniConnect.API.Middleware
{
    public class TenantMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ITenantService tenantService, OmniConnectContext dbContext)
        {
            if (context.Request.Headers.TryGetValue("X-Tenant-Key", out var apiKey))
            {
                var tenant = await dbContext.Tenants.FirstOrDefaultAsync(t => t.ApiKey == apiKey.ToString() && t.IsActive);
                if (tenant != null)
                {
                    tenantService.SetTenant(tenant);
                }
            }

            await _next(context);
        }
    }
}
