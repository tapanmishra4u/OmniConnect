using Microsoft.EntityFrameworkCore;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Interfaces;
using OmniConnect.Core.Models;
using OmniConnect.Infrastructure.Data;
using System;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace OmniConnect.Infrastructure.Services
{
    public class WebhookService : IWebhookService
    {
        private readonly Channel<WebhookEvent> _channel;
        private readonly OmniConnectContext _context;

        public WebhookService(Channel<WebhookEvent> channel, OmniConnectContext context)
        {
            _channel = channel;
            _context = context;
        }

        public async Task QueueWebhookAsync(Message message)
        {
            // Get tenant with webhook URL
            var tenant = await _context.Tenants.FindAsync(message.TenantId);
            
            if (tenant == null || string.IsNullOrEmpty(tenant.WebhookUrl))
            {
                // No webhook configured, skip
                return;
            }

            var webhookEvent = new WebhookEvent
            {
                EventType = "message.status_changed",
                MessageId = message.Id,
                Status = message.Status.ToString().ToLower(),
                Type = message.Type.ToString().ToLower(),
                To = message.To,
                Timestamp = DateTime.UtcNow,
                WebhookId = Guid.NewGuid().ToString("N"),
                TenantWebhookUrl = tenant.WebhookUrl,
                TenantId = tenant.Id
            };

            await _channel.Writer.WriteAsync(webhookEvent);
        }
    }
}
