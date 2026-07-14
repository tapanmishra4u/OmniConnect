namespace OmniConnect.Core.Configuration
{
    public class RateLimitOptions
    {
        public int RequestsPerMinute { get; set; } = 100;
        public int RequestsPerHour { get; set; } = 1000;
    }
}
