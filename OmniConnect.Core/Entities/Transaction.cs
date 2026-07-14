using OmniConnect.Core.Enums;
using System;

namespace OmniConnect.Core.Entities
{
    public class Transaction : BaseEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; }

        public decimal Amount { get; set; } // Positive for purchase, negative for usage
        public TransactionType Type { get; set; }
        public string Description { get; set; }
    }
}
