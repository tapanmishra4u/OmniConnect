using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;
using OmniConnect.Core.Interfaces;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace OmniConnect.Infrastructure.Services
{
    public class SmsService : IMessageService
    {
        private readonly ILogger<SmsService> _logger;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public SmsService(ILogger<SmsService> logger, IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();
        }

        public MessageType Type => MessageType.Sms;

        public async Task<bool> SendAsync(Message message)
        {
            try
            {
                var provider = _configuration["Providers:SMS:Provider"];
                
                if (provider == "Custom")
                {
                    return await SendViaCustomGatewayAsync(message);
                }
                else
                {
                    // Mock mode - for now, until you implement your own SMS gateway
                    _logger.LogInformation($"[SMS-Mock] Sending to {message.To}: {message.Content}");
                    await Task.Delay(100);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send SMS to {message.To}");
                message.FailureReason = $"SMS error: {ex.Message}";
                return false;
            }
        }

        private async Task<bool> SendViaCustomGatewayAsync(Message message)
        {
            // This connects to YOUR OWN SMS gateway API
            var gatewayUrl = _configuration["Providers:SMS:Custom:GatewayUrl"];
            var apiKey = _configuration["Providers:SMS:Custom:ApiKey"];

            if (string.IsNullOrEmpty(gatewayUrl))
            {
                _logger.LogInformation($"[SMS-Mock] Custom gateway not configured. Mock sending to {message.To}");
                return true;
            }

            var payload = new
            {
                to = message.To,
                from = message.From,
                body = message.Content
            };

            var request = new HttpRequestMessage(HttpMethod.Post, gatewayUrl)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            if (!string.IsNullOrEmpty(apiKey))
            {
                request.Headers.Add("X-API-Key", apiKey);
            }

            var response = await _httpClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"[SMS-Custom] Successfully sent to {message.To} via custom gateway");
                message.ExternalProviderId = Guid.NewGuid().ToString();
                return true;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError($"[SMS-Custom] Failed to send to {message.To}. Status: {response.StatusCode}, Error: {error}");
                message.FailureReason = $"Gateway error: {response.StatusCode}";
                return false;
            }
        }
    }
}
