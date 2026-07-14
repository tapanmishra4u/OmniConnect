using System;
using System.ComponentModel.DataAnnotations;
using OmniConnect.Core.Enums;

namespace OmniConnect.Core.Entities
{
    public class MessageTemplate
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string Name { get; set; } = string.Empty;
        public MessageType Type { get; set; }
        public string? Subject { get; set; } // For email only
        public string Content { get; set; } = string.Empty;
        public string[] Variables { get; set; } = Array.Empty<string>(); // e.g., ["name", "code"]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public Tenant? Tenant { get; set; }
    }
}
