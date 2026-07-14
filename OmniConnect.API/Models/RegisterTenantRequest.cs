namespace OmniConnect.API.Models
{
    public class RegisterTenantRequest
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public string? WebhookUrl { get; set; }
    }
}
