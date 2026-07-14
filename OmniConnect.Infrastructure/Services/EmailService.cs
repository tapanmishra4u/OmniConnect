using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;
using OmniConnect.Core.Interfaces;
using MailKit.Net.Smtp;
using MimeKit;
using System;
using System.Threading.Tasks;

namespace OmniConnect.Infrastructure.Services
{
    public class EmailService : IMessageService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly IConfiguration _configuration;

        public EmailService(ILogger<EmailService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public MessageType Type => MessageType.Email;

        public async Task<bool> SendAsync(Message message)
        {
            try
            {
                var smtpHost = _configuration["Providers:Email:SMTP:Host"];
                var smtpPort = int.Parse(_configuration["Providers:Email:SMTP:Port"] ?? "587");
                var smtpUser = _configuration["Providers:Email:SMTP:Username"];
                var smtpPassword = _configuration["Providers:Email:SMTP:Password"];
                var fromEmail = _configuration["Providers:Email:SMTP:FromEmail"];
                var fromName = _configuration["Providers:Email:SMTP:FromName"];

                // If SMTP not configured, use mock mode
                if (string.IsNullOrEmpty(smtpHost))
                {
                    _logger.LogInformation($"[Email-Mock] Sending to {message.To}: {message.Subject}");
                    await Task.Delay(100);
                    return true;
                }

                // Build email using MimeKit
                var email = new MimeMessage();
                email.From.Add(new MailboxAddress(fromName, fromEmail));
                email.To.Add(MailboxAddress.Parse(message.To));
                email.Subject = message.Subject;
                email.Body = new TextPart("html") { Text = message.Content };

                // Send via SMTP
                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(smtpHost, smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                
                if (!string.IsNullOrEmpty(smtpUser))
                {
                    await smtp.AuthenticateAsync(smtpUser, smtpPassword);
                }

                var result = await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);

                _logger.LogInformation($"[Email-SMTP] Successfully sent to {message.To} via {smtpHost}");
                message.ExternalProviderId = Guid.NewGuid().ToString(); // Generate tracking ID
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send email to {message.To}");
                message.FailureReason = $"Email error: {ex.Message}";
                return false;
            }
        }
    }
}
