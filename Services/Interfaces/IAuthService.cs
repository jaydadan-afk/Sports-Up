using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public class AuthResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public SessionUser? User { get; set; }
    }

    /// <summary>The signed-in person. Kept (encrypted) in the browser tab's session storage.</summary>
    public class SessionUser
    {
        public int UserId { get; set; }
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";            // Admin, SportsCoordinator or Student
        public string DisplayName { get; set; } = "";
        public int? CoordinatorId { get; set; }           // only for coordinators
    }

    public interface IAuthService
    {
        Task<AuthResult> LoginAsync(string username, string password);

        /// <summary>Creates the default Admin (username "admin") when no Admin exists yet.</summary>
        Task EnsureAdminAsync();

        /// <summary>Hashes a password the same way for every account.</summary>
        string HashPassword(string username, string password);

        Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
    }
}
