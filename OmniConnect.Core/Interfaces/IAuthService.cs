using OmniConnect.Core.Entities;
using System.Threading.Tasks;

namespace OmniConnect.Core.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResult> LoginAsync(string email, string password);
        Task<AuthResult> RefreshTokenAsync(string refreshToken);
        Task RevokeTokenAsync(string refreshToken);
        Task<User> RegisterUserAsync(int tenantId, string email, string password, string role);
    }

    public class AuthResult
    {
        public bool Success { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public string? Error { get; set; }
    }
}
