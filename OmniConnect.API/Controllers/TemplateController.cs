using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;
using OmniConnect.Infrastructure.Data;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace OmniConnect.API.Controllers
{
    [ApiController]
    [Route("api/templates")]
    public class TemplateController : ControllerBase
    {
        private readonly OmniConnectContext _context;

        public TemplateController(OmniConnectContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ListTemplates([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            var query = _context.MessageTemplates
                .Where(t => t.TenantId == tenantId)
                .OrderByDescending(t => t.CreatedAt);

            var total = await query.CountAsync();
            var templates = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                data = templates,
                pagination = new
                {
                    page,
                    pageSize,
                    total,
                    totalPages = (int)Math.Ceiling(total / (double)pageSize)
                }
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetTemplate(Guid id)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            var template = await _context.MessageTemplates
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId);

            if (template == null)
                return NotFound(new { error = "Template not found" });

            return Ok(template);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTemplate([FromBody] CreateTemplateRequest request)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            // Extract variables from content ({{variableName}})
            var variables = ExtractVariables(request.Content);
            if (request.Subject != null)
                variables = variables.Union(ExtractVariables(request.Subject)).ToArray();

            var template = new MessageTemplate
            {
                TenantId = tenantId,
                Name = request.Name,
                Type = request.Type,
                Subject = request.Subject,
                Content = request.Content,
                Variables = variables
            };

            _context.MessageTemplates.Add(template);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTemplate), new { id = template.Id }, template);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] UpdateTemplateRequest request)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            var template = await _context.MessageTemplates
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId);

            if (template == null)
                return NotFound(new { error = "Template not found" });

            template.Name = request.Name ?? template.Name;
            template.Subject = request.Subject ?? template.Subject;
            template.Content = request.Content ?? template.Content;
            template.UpdatedAt = DateTime.UtcNow;

            // Re-extract variables
            var variables = ExtractVariables(template.Content);
            if (template.Subject != null)
                variables = variables.Union(ExtractVariables(template.Subject)).ToArray();
            template.Variables = variables;

            await _context.SaveChangesAsync();

            return Ok(template);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTemplate(Guid id)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            var template = await _context.MessageTemplates
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId);

            if (template == null)
                return NotFound(new { error = "Template not found" });

            _context.MessageTemplates.Remove(template);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private string[] ExtractVariables(string content)
        {
            var regex = new Regex(@"\{\{(\w+)\}\}");
            var matches = regex.Matches(content);
            return matches.Select(m => m.Groups[1].Value).Distinct().ToArray();
        }
    }

    public class CreateTemplateRequest
    {
        public string Name { get; set; } = string.Empty;
        public MessageType Type { get; set; }
        public string? Subject { get; set; }
        public string Content { get; set; } = string.Empty;
    }

    public class UpdateTemplateRequest
    {
        public string? Name { get; set; }
        public string? Subject { get; set; }
        public string? Content { get; set; }
    }
}
