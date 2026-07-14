using System.Threading.Tasks;
using OmniConnect.Core.Entities;
using OmniConnect.Core.Enums;

namespace OmniConnect.Core.Interfaces
{
    public interface IMessageService
    {
        Task<bool> SendAsync(Message message);
        MessageType Type { get; }
    }
}
