using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OmniConnect.API.Models;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;
using OmniConnect.Infrastructure.Data;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Linq;
using System.Threading.Tasks;

namespace OmniConnect.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TenantsController : ControllerBase
    {
        private readonly OmniConnectContext _context;

        public TenantsController(OmniConnectContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterTenantRequest request)
        {
            // Generate a unique API key
            var apiKey = Guid.NewGuid().ToString("N");

            var tenant = new Tenant
            {
                Name = request.Name,
                Email = request.Email,
                ApiKey = apiKey,
                Credits = 100, // Free tier starting credits
                IsActive = true,
                WebhookUrl = request.WebhookUrl ?? string.Empty
            };

            _context.Tenants.Add(tenant);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                TenantId = tenant.Id,
                ApiKey = apiKey,
                Credits = tenant.Credits,
                Message = "Tenant registered successfully. Save your API key securely."
            });
        }

        /// <summary>
        /// Get current tenant information
        /// </summary>
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentTenant()
        {
            var tenantId = (int)HttpContext.Items["TenantId"]!;
            
            var tenant = await _context.Tenants.FindAsync(tenantId);
            
            if (tenant == null)
                return NotFound(new { error = "Tenant not found" });

            return Ok(new
            {
                tenant.Id,
                tenant.Name,
                tenant.Email,
                tenant.Credits,
                tenant.IsActive,
                tenant.CreatedAt,
                tenant.WebhookUrl
            });
        }

        /// <summary>
        /// Get current tenant usage statistics
        /// </summary>
        [HttpGet("me/usage")]
        public async Task<IActionResult> GetUsageStatistics()
        {
            var tenantId = (int)HttpContext.Items["TenantId"]!;

            var totalMessages = await _context.Messages
                .Where(m => m.TenantId == tenantId)
                .CountAsync();

            var messagesByStatus = await _context.Messages
                .Where(m => m.TenantId == tenantId)
                .GroupBy(m => m.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();

            var messagesByType = await _context.Messages
                .Where(m => m.TenantId == tenantId)
                .GroupBy(m => m.Type)
                .Select(g => new { Type = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();

            var totalCreditsSpent = await _context.Transactions
                .Where(t => t.TenantId == tenantId && t.Type == TransactionType.Debit)
                .SumAsync(t => t.Amount);

            var recentMessages = await _context.Messages
                .Where(m => m.TenantId == tenantId)
                .OrderByDescending(m => m.CreatedAt)
                .Take(10)
                .Select(m => new
                {
                    m.Id,
                    Type = m.Type.ToString(),
                    Status = m.Status.ToString(),
                    m.To,
                    m.CreatedAt
                })
                .ToListAsync();

            var tenant = await _context.Tenants.FindAsync(tenantId);

            return Ok(new
            {
                tenant = new
                {
                    tenant!.Name,
                    tenant.Credits
                },
                usage = new
                {
                    totalMessages,
                    messagesByStatus,
                    messagesByType,
                    totalCreditsSpent
                },
                recentMessages
            });
        }

        /// <summary>
        /// Update tenant settings
        /// </summary>
        [HttpPatch("me")]
        public async Task<IActionResult> UpdateTenant([FromBody] UpdateTenantRequest request)
        {
            var tenantId = (int)HttpContext.Items["TenantId"]!;
            
            var tenant = await _context.Tenants.FindAsync(tenantId);
            
            if (tenant == null)
                return NotFound(new { error = "Tenant not found" });

            if (!string.IsNullOrEmpty(request.Name))
                tenant.Name = request.Name;

            if (!string.IsNullOrEmpty(request.Email))
                tenant.Email = request.Email;

            if (request.WebhookUrl != null)
                tenant.WebhookUrl = request.WebhookUrl;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Tenant updated successfully",
                tenant = new
                {
                    tenant.Id,
                    tenant.Name,
                    tenant.Email,
                    tenant.WebhookUrl
                }
            });
        }
    }

    public class UpdateTenantRequest
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? WebhookUrl { get; set; }
    }
}
