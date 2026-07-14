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
    public class WhatsappService : IMessageService
    {
        private readonly ILogger<WhatsappService> _logger;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public WhatsappService(ILogger<WhatsappService> logger, IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();
        }

        public MessageType Type => MessageType.Whatsapp;

        public async Task<bool> SendAsync(Message message)
        {
            try
            {
                var provider = _configuration["Providers:WhatsApp:Provider"];
                
                if (provider == "Custom")
                {
                    return await SendViaCustomGatewayAsync(message);
                }
                else
                {
                    // Mock mode - for now, until you implement your own WhatsApp gateway
                    _logger.LogInformation($"[WhatsApp-Mock] Sending to {message.To}: {message.Content}");
                    await Task.Delay(100);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send WhatsApp message to {message.To}");
                message.FailureReason = $"WhatsApp error: {ex.Message}";
                return false;
            }
        }

        private async Task<bool> SendViaCustomGatewayAsync(Message message)
        {
            // This connects to YOUR OWN WhatsApp gateway API
            // You could use open-source solutions like WhatsApp Web.js, Baileys, or your own implementation
            var gatewayUrl = _configuration["Providers:WhatsApp:Custom:GatewayUrl"];
            var apiKey = _configuration["Providers:WhatsApp:Custom:ApiKey"];

            if (string.IsNullOrEmpty(gatewayUrl))
            {
                _logger.LogInformation($"[WhatsApp-Mock] Custom gateway not configured. Mock sending to {message.To}");
                return true;
            }

            var payload = new
            {
                to = message.To,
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
                _logger.LogInformation($"[WhatsApp-Custom] Successfully sent to {message.To} via custom gateway");
                message.ExternalProviderId = Guid.NewGuid().ToString();
                return true;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError($"[WhatsApp-Custom] Failed to send to {message.To}. Status: {response.StatusCode}, Error: {error}");
                message.FailureReason = $"Gateway error: {response.StatusCode}";
                return false;
            }
        }
    }
}
