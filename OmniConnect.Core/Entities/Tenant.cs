using System;
using System.Collections.Generic;

namespace OmniConnect.Core.Entities
{
    public class Tenant : BaseEntity
    {
        public string Name { get; set; }
        public string ApiKey { get; set; }
        public decimal Credits { get; set; }
        public string Email { get; set; }
        public string WebhookUrl { get; set; }
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public ICollection<Message> Messages { get; set; }
        public ICollection<Transaction> Transactions { get; set; }
    }
}
