using OmniConnect.Core.Enums;
using System;

namespace OmniConnect.Core.Entities
{
    public class User : BaseEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; }

        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
