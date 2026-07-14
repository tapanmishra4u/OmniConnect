using Prometheus;
using System.Diagnostics;

namespace OmniConnect.API.Middleware
{
    public class MetricsMiddleware
    {
        private readonly RequestDelegate _next;

        // Metrics
        private static readonly Counter RequestsTotal = Metrics
            .CreateCounter("http_requests_total", "Total HTTP requests",
                new CounterConfiguration { LabelNames = new[] { "method", "endpoint", "status" } });

        private static readonly Histogram RequestDuration = Metrics
            .CreateHistogram("http_request_duration_seconds", "HTTP request duration in seconds",
                new HistogramConfiguration { LabelNames = new[] { "method", "endpoint" } });

        private static readonly Counter MessagesTotal = Metrics
            .CreateCounter("messages_sent_total", "Total messages sent",
                new CounterConfiguration { LabelNames = new[] { "type", "status" } });

        private static readonly Gauge ActiveTenants = Metrics
            .CreateGauge("active_tenants", "Number of active tenants");

        public MetricsMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? "/";
            var method = context.Request.Method;

            var sw = Stopwatch.StartNew();
            try
            {
                await _next(context);
            }
            finally
            {
                sw.Stop();

                var statusCode = context.Response.StatusCode.ToString();
                RequestsTotal.WithLabels(method, path, statusCode).Inc();
                RequestDuration.WithLabels(method, path).Observe(sw.Elapsed.TotalSeconds);
            }
        }

        public static void IncrementMessageMetric(string type, string status)
        {
            MessagesTotal.WithLabels(type, status).Inc();
        }

        public static void SetActiveTenants(int count)
        {
            ActiveTenants.Set(count);
        }
    }
}
