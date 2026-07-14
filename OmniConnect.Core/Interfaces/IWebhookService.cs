using OmniConnect.Core.Entities;
using System.Threading.Tasks;

namespace OmniConnect.Core.Interfaces
{
    public interface IWebhookService
    {
        Task QueueWebhookAsync(Message message);
    }
}
