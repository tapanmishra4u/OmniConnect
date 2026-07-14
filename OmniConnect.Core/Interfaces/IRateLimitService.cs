using System.Threading.Tasks;

namespace OmniConnect.Core.Interfaces
{
    public class RateLimitResult
    {
        public bool IsAllowed { get; set; }
        public int Limit { get; set; }
        public int Remaining { get; set; }
        public long ResetAt { get; set; } // Unix timestamp
    }

    public interface IRateLimitService
    {
        Task<RateLimitResult> CheckRateLimitAsync(int tenantId);
    }
}
