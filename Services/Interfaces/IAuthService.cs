using SportsUp.DTOs;

namespace SportsUp.Services.Interfaces
{
    public interface IAuthService
    {
        /// <summary>Returns null when the email or password is wrong.</summary>
        Task<LoginResponseDTO?> LoginAsync(LoginRequestDTO request);
    }
}
