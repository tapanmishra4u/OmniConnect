using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;

namespace OmniConnect.API.Models
{
    public class SendMessageRequest
    {
        public MessageType Type { get; set; }
        public string To { get; set; }
        public string From { get; set; }
        public string? Subject { get; set; } // Optional, for Email
        public string Content { get; set; }
    }
}
