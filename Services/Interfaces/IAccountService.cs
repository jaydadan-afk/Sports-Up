using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    /// <summary>Student sign-in accounts and their Admin approval.</summary>
    public interface IAccountService
    {
        Task<List<AccountRequest>> GetStudentAccountsAsync();

        /// <summary>New accounts always start as Pending. Returns an error message, or null when it worked.</summary>
        Task<string?> CreateStudentAsync(string fullName, string username, string password);
        Task<string?> UpdateStudentAsync(int userId, string fullName, string username, string? newPassword);

        /// <summary>Active = approved (the student can sign in), Declined, or Pending.</summary>
        Task SetStatusAsync(int userId, string status);
        Task<string?> DeleteAsync(int userId);
    }
}
