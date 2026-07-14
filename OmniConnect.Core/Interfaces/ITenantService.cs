using OmniConnect.Core.Entities;

namespace OmniConnect.Core.Interfaces
{
    public interface ITenantService
    {
        Tenant? CurrentTenant { get; }
        void SetTenant(Tenant tenant);
    }
}
