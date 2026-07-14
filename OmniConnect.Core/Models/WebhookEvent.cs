using System;

namespace OmniConnect.Core.Models
{
    public class WebhookEvent
    {
        public string EventType { get; set; } = "message.status_changed";
        public int MessageId { get; set; }
        public string Status { get; set; }
        public string Type { get; set; }
        public string To { get; set; }
        public DateTime Timestamp { get; set; }
        public string WebhookId { get; set; }
        public string TenantWebhookUrl { get; set; }
        public int TenantId { get; set; }
    }
}
