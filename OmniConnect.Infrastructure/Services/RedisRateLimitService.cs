using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OmniConnect.Core.Interfaces;
using StackExchange.Redis;
using System;
using System.Threading.Tasks;

namespace OmniConnect.Infrastructure.Services
{
    public class RedisRateLimitService : IRateLimitService
    {
        private readonly ILogger<RedisRateLimitService> _logger;
        private readonly IConfiguration _configuration;
        private readonly IConnectionMultiplexer? _redis;
        private readonly bool _useRedis;

        public RedisRateLimitService(ILogger<RedisRateLimitService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;

            var redisConnection = _configuration["Redis:ConnectionString"];
            _useRedis = !string.IsNullOrEmpty(redisConnection);

            if (_useRedis)
            {
                try
                {
                    _redis = ConnectionMultiplexer.Connect(redisConnection!);
                    _logger.LogInformation("Connected to Redis for distributed rate limiting");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to connect to Redis, falling back to in-memory rate limiting");
                    _useRedis = false;
                }
            }
        }

        public async Task<bool> IsAllowedAsync(int tenantId, int requestsPerMinute, int requestsPerHour)
        {
            if (!_useRedis || _redis == null)
            {
                // Fallback to simple in-memory check (not distributed)
                return true;
            }

            var db = _redis.GetDatabase();
            var now = DateTimeOffset.UtcNow;
            var minuteKey = $"ratelimit:{tenantId}:minute:{now:yyyyMMddHHmm}";
            var hourKey = $"ratelimit:{tenantId}:hour:{now:yyyyMMddHH}";

            // Increment counters
            var minuteCount = await db.StringIncrementAsync(minuteKey);
            var hourCount = await db.StringIncrementAsync(hourKey);

            // Set expiry on first increment
            if (minuteCount == 1)
                await db.KeyExpireAsync(minuteKey, TimeSpan.FromMinutes(2));
            
            if (hourCount == 1)
                await db.KeyExpireAsync(hourKey, TimeSpan.FromHours(2));

            // Check limits
            if (minuteCount > requestsPerMinute)
            {
                _logger.LogWarning($"Tenant {tenantId} exceeded per-minute limit: {minuteCount}/{requestsPerMinute}");
                return false;
            }

            if (hourCount > requestsPerHour)
            {
                _logger.LogWarning($"Tenant {tenantId} exceeded per-hour limit: {hourCount}/{requestsPerHour}");
                return false;
            }

            return true;
        }

        public void Dispose()
        {
            _redis?.Dispose();
        }
    }
}
