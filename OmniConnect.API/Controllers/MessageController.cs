using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OmniConnect.API.Models;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;
using OmniConnect.Core.Interfaces;
using OmniConnect.Core.Models;
using OmniConnect.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OmniConnect.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MessagesController : ControllerBase
    {
        private readonly OmniConnectContext _context;
        private readonly ITenantService _tenantService;
        private readonly IEnumerable<IMessageService> _messageServices;
        private readonly IWebhookService _webhookService;

        public MessagesController(
            OmniConnectContext context,
            ITenantService tenantService,
            IEnumerable<IMessageService> messageServices,
            IWebhookService webhookService)
        {
            _context = context;
            _tenantService = tenantService;
            _messageServices = messageServices;
            _webhookService = webhookService;
        }

        /// <summary>
        /// List messages with pagination and filtering
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<object>>> GetMessages([FromQuery] MessageQueryParameters query)
        {
            var tenantId = (int)HttpContext.Items["TenantId"]!;

            // Start with base query
            var messagesQuery = _context.Messages
                .Where(m => m.TenantId == tenantId)
                .AsQueryable();

            // Apply filters
            if (query.Status.HasValue)
                messagesQuery = messagesQuery.Where(m => m.Status == query.Status.Value);

            if (query.Type.HasValue)
                messagesQuery = messagesQuery.Where(m => m.Type == query.Type.Value);

            if (query.DateFrom.HasValue)
                messagesQuery = messagesQuery.Where(m => m.CreatedAt >= query.DateFrom.Value);

            if (query.DateTo.HasValue)
                messagesQuery = messagesQuery.Where(m => m.CreatedAt <= query.DateTo.Value);

            if (!string.IsNullOrEmpty(query.To))
                messagesQuery = messagesQuery.Where(m => m.To.Contains(query.To));

            // Get total count before pagination
            var totalCount = await messagesQuery.CountAsync();

            // Apply sorting
            messagesQuery = query.SortBy?.ToLower() switch
            {
                "status" => query.SortOrder?.ToLower() == "asc" 
                    ? messagesQuery.OrderBy(m => m.Status) 
                    : messagesQuery.OrderByDescending(m => m.Status),
                "type" => query.SortOrder?.ToLower() == "asc" 
                    ? messagesQuery.OrderBy(m => m.Type) 
                    : messagesQuery.OrderByDescending(m => m.Type),
                _ => query.SortOrder?.ToLower() == "asc" 
                    ? messagesQuery.OrderBy(m => m.CreatedAt) 
                    : messagesQuery.OrderByDescending(m => m.CreatedAt)
            };

            // Apply pagination
            var messages = await messagesQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(m => new
                {
                    m.Id,
                    Type = m.Type.ToString(),
                    m.To,
                    m.From,
                    m.Subject,
                    Status = m.Status.ToString(),
                    m.FailureReason,
                    m.CreatedAt
                })
                .ToListAsync();

            var result = new PagedResult<object>
            {
                Data = messages.Cast<object>().ToList(),
                Pagination = new PaginationMetadata
                {
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
                }
            };

            return Ok(result);
        }

        /// <summary>
        /// Send a new message (Email, SMS, or WhatsApp)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Send([FromBody] SendMessageRequest request)
        {
            var tenant = _tenantService.CurrentTenant;
            if (tenant == null)
            {
                return Unauthorized(new { Message = "Valid X-Tenant-Key header is required" });
            }

            // Freemium check - ensure tenant has credits
            if (tenant.Credits < 1)
            {
                return BadRequest(new { Message = "Insufficient credits. Please top up your account." });
            }

            // Create message entity
            var message = new Message
            {
                TenantId = tenant.Id,
                Type = request.Type,
                To = request.To,
                From = request.From,
                Subject = request.Subject,
                Content = request.Content,
                Status = MessageStatus.Pending
            };

            _context.Messages.Add(message);

            // Deduct credit immediately
            tenant.Credits -= 1;

            // Log transaction
            var transaction = new Transaction
            {
                TenantId = tenant.Id,
                Amount = -1,
                Type = TransactionType.UsageCharge,
                Description = $"{request.Type} message to {request.To}"
            };
            _context.Transactions.Add(transaction);

            await _context.SaveChangesAsync();

            // Get appropriate service
            var service = _messageServices.FirstOrDefault(s => s.Type == request.Type);
            if (service == null)
            {
                return BadRequest(new { Message = $"Service for {request.Type} is not available" });
            }

            // Send message asynchronously
            var success = await service.SendAsync(message);

            // Update message status
            message.Status = success ? MessageStatus.Sent : MessageStatus.Failed;
            if (!success)
            {
                message.FailureReason = "Service unavailable";
            }

            await _context.SaveChangesAsync();

            // Queue webhook notification (async, non-blocking)
            _ = _webhookService.QueueWebhookAsync(message);

            return Ok(new
            {
                MessageId = message.Id,
                Status = message.Status.ToString(),
                CreditsRemaining = tenant.Credits
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetStatus(int id)
        {
            var tenant = _tenantService.CurrentTenant;
            if (tenant == null)
            {
                return Unauthorized(new { Message = "Valid X-Tenant-Key header is required" });
            }

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenant.Id);

            if (message == null)
            {
                return NotFound();
            }

            return Ok(new
            {
                MessageId = message.Id,
                Type = message.Type.ToString(),
                To = message.To,
                Status = message.Status.ToString(),
                FailureReason = message.FailureReason,
                CreatedAt = message.CreatedAt
            });
        }

        [HttpPost("bulk")]
        public async Task<IActionResult> SendBulk([FromBody] BulkMessageRequest request)
        {
            var tenant = _tenantService.CurrentTenant;
            if (tenant == null)
                return Unauthorized(new { Message = "Valid X-Tenant-Key header is required" });

            if (request.Messages.Length > 100)
                return BadRequest(new { Message = "Bulk limit is 100 messages" });

            var totalCost = request.Messages.Length;
            if (tenant.Credits < totalCost)
                return BadRequest(new { Message = $"Insufficient credits. Required: {totalCost}, Available: {tenant.Credits}" });

            tenant.Credits -= totalCost;
            var results = new List<object>();

            foreach (var msg in request.Messages)
            {
                var service = _messageServices.FirstOrDefault(s => s.Type == msg.Type);
                if (service == null)
                {
                    results.Add(new { to = msg.To, status = "Failed", error = "Invalid message type" });
                    continue;
                }

                var message = new Message
                {
                    TenantId = tenant.Id,
                    Type = msg.Type,
                    To = msg.To,
                    From = msg.From,
                    Subject = msg.Subject,
                    Content = msg.Content,
                    Status = MessageStatus.Pending
                };

                _context.Messages.Add(message);
                var sent = await service.SendAsync(message);
                message.Status = sent ? MessageStatus.Sent : MessageStatus.Failed;

                results.Add(new { to = message.To, messageId = message.Id, status = message.Status.ToString(), failureReason = message.FailureReason });
            }

            await _context.SaveChangesAsync();

            var successCount = results.Count(r => ((dynamic)r).status == "Sent");
            return Ok(new { totalSent = request.Messages.Length, successCount, failedCount = request.Messages.Length - successCount, creditsUsed = totalCost, results });
        }
    }

    public class BulkMessageRequest
    {
        public SendMessageRequest[] Messages { get; set; } = Array.Empty<SendMessageRequest>();
    }
}
