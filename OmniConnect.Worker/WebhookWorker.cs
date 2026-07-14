using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Models;
using OmniConnect.Infrastructure.Data;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace OmniConnect.Worker
{
    public class WebhookWorker : BackgroundService
    {
        private readonly Channel<WebhookEvent> _channel;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<WebhookWorker> _logger;
        private readonly HttpClient _httpClient;

        public WebhookWorker(
            Channel<WebhookEvent> channel,
            IServiceScopeFactory scopeFactory,
            ILogger<WebhookWorker> logger,
            IHttpClientFactory httpClientFactory)
        {
            _channel = channel;
            _scopeFactory = scopeFactory;
            _logger = logger;
            _httpClient = httpClientFactory.CreateClient("WebhookClient");
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Webhook Worker started");

            await foreach (var webhookEvent in _channel.Reader.ReadAllAsync(stoppingToken))
            {
                await ProcessWebhookAsync(webhookEvent, stoppingToken);
            }
        }

        private async Task ProcessWebhookAsync(WebhookEvent webhookEvent, CancellationToken cancellationToken)
        {
            const int maxRetries = 3;
            int attempt = 0;
            bool success = false;
            string response = string.Empty;
            int statusCode = 0;

            while (attempt < maxRetries && !success && !cancellationToken.IsCancellationRequested)
            {
                attempt++;
                
                try
                {
                    var payload = new
                    {
                        webhookEvent.EventType,
                        webhookEvent.MessageId,
                        webhookEvent.Status,
                        webhookEvent.Type,
                        webhookEvent.To,
                        webhookEvent.Timestamp,
                        webhookEvent.WebhookId
                    };

                    var content = new StringContent(
                        JsonSerializer.Serialize(payload),
                        Encoding.UTF8,
                        "application/json");

                    var httpResponse = await _httpClient.PostAsync(webhookEvent.TenantWebhookUrl, content, cancellationToken);
                    statusCode = (int)httpResponse.StatusCode;
                    response = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

                    if (httpResponse.IsSuccessStatusCode)
                    {
                        success = true;
                        _logger.LogInformation(
                            "Webhook delivered successfully. MessageId: {MessageId}, URL: {Url}, Attempt: {Attempt}",
                            webhookEvent.MessageId, webhookEvent.TenantWebhookUrl, attempt);
                    }
                    else
                    {
                        _logger.LogWarning(
                            "Webhook delivery failed. MessageId: {MessageId}, StatusCode: {StatusCode}, Attempt: {Attempt}/{MaxRetries}",
                            webhookEvent.MessageId, statusCode, attempt, maxRetries);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Webhook delivery exception. MessageId: {MessageId}, URL: {Url}, Attempt: {Attempt}/{MaxRetries}",
                        webhookEvent.MessageId, webhookEvent.TenantWebhookUrl, attempt, maxRetries);
                    
                    response = ex.Message;
                }

                // Exponential backoff if failed and have retries left
                if (!success && attempt < maxRetries)
                {
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                    await Task.Delay(delay, cancellationToken);
                }
            }

            // Log to database
            await LogWebhookUsageAsync(webhookEvent, success, statusCode, response);
        }

        private async Task LogWebhookUsageAsync(WebhookEvent webhookEvent, bool success, int statusCode, string response)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OmniConnectContext>();

            var webhookUsage = new WebhookUsage
            {
                TenantId = webhookEvent.TenantId,
                Url = webhookEvent.TenantWebhookUrl,
                Payload = JsonSerializer.Serialize(webhookEvent),
                StatusCode = statusCode,
                Success = success,
                Response = response?.Length > 500 ? response.Substring(0, 500) : response
            };

            context.WebhookUsages.Add(webhookUsage);
            await context.SaveChangesAsync();
        }
    }
}
