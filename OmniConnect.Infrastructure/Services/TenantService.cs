using OmniConnect.Core.Entities;
using OmniConnect.Core.Interfaces;
using System.Threading;

namespace OmniConnect.Infrastructure.Services
{
    public class TenantService : ITenantService
    {
        private readonly AsyncLocal<Tenant?> _currentTenant = new AsyncLocal<Tenant?>();

        public Tenant? CurrentTenant => _currentTenant.Value;

        public void SetTenant(Tenant tenant)
        {
            _currentTenant.Value = tenant;
        }
    }
}
