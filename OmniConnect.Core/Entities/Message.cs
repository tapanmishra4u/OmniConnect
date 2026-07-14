using OmniConnect.Core.Enums;
using System;

namespace OmniConnect.Core.Entities
{
    public class Message : BaseEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; }

        public MessageType Type { get; set; }
        public string To { get; set; }
        public string From { get; set; }
        public string Subject { get; set; } // For Email
        public string Content { get; set; }
        public MessageStatus Status { get; set; } = MessageStatus.Pending;
        public string? ExternalProviderId { get; set; } // ID from Twilio/SendGrid etc.
        public string? FailureReason { get; set; }
    }
}
