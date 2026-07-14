using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using OmniConnect.Core.Configuration;
using OmniConnect.Core.Interfaces;
using System;
using System.Threading.Tasks;

namespace OmniConnect.Infrastructure.Services
{
    public class RateLimitService : IRateLimitService
    {
        private readonly IMemoryCache _cache;
        private readonly RateLimitOptions _options;

        public RateLimitService(IMemoryCache cache, IOptions<RateLimitOptions> options)
        {
            _cache = cache;
            _options = options.Value;
        }

        public Task<RateLimitResult> CheckRateLimitAsync(int tenantId)
        {
            var now = DateTimeOffset.UtcNow;
            var minuteKey = $"ratelimit:tenant:{tenantId}:minute:{now:yyyyMMddHHmm}";
            var hourKey = $"ratelimit:tenant:{tenantId}:hour:{now:yyyyMMddHH}";

            // Get or create minute counter
            var minuteCount = _cache.GetOrCreate(minuteKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                return 0;
            });

            // Get or create hour counter
            var hourCount = _cache.GetOrCreate(hourKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2);
                return 0;
            });

            // Check limits
            var isAllowed = minuteCount < _options.RequestsPerMinute && hourCount < _options.RequestsPerHour;

            if (isAllowed)
            {
                // Increment counters
                _cache.Set(minuteKey, minuteCount + 1, TimeSpan.FromMinutes(2));
                _cache.Set(hourKey, hourCount + 1, TimeSpan.FromHours(2));
            }

            var result = new RateLimitResult
            {
                IsAllowed = isAllowed,
                Limit = _options.RequestsPerMinute,
                Remaining = Math.Max(0, _options.RequestsPerMinute - minuteCount - 1),
                ResetAt = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero)
                    .AddMinutes(1).ToUnixTimeSeconds()
            };

            return Task.FromResult(result);
        }
    }
}
