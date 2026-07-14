using OmniConnect.Core.Enums;
using System;

namespace OmniConnect.API.Models
{
    public class MessageQueryParameters
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;
        public string? SortBy { get; set; } = "CreatedAt";
        public string? SortOrder { get; set; } = "desc";
        
        // Filters
        public MessageStatus? Status { get; set; }
        public MessageType? Type { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? To { get; set; }
    }
}
