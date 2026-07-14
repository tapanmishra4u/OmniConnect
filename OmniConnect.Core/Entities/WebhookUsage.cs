using System;

namespace OmniConnect.Core.Entities
{
    public class WebhookUsage : BaseEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; }

        public string Url { get; set; }
        public string Payload { get; set; }
        public int StatusCode { get; set; }
        public bool Success { get; set; }
        public string Response { get; set; }
    }
}
