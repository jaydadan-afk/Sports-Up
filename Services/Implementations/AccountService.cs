using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class AccountService : IAccountService
    {
        private readonly DatabaseConnection _db;
        private readonly IAuthService _auth;

        public AccountService(DatabaseConnection db, IAuthService auth)
        {
            _db = db;
            _auth = auth;
        }

        public async Task<List<AccountRequest>> GetStudentAccountsAsync()
        {
            await using var db = _db.Create();
            return (await db.QueryAsync<AccountRequest>(@"
                SELECT u.UserId,
                       COALESCE(NULLIF(u.FullName, ''), NULLIF(LTRIM(s.FirstName + ' ' + s.LastName), ''), u.Username) AS FullName,
                       u.Username, u.Status, u.CreatedAt
                FROM dbo.Users u
                LEFT JOIN dbo.Students s ON s.UserId = u.UserId
                WHERE u.Role = 'Student'
                ORDER BY u.CreatedAt DESC")).ToList();
        }

        public async Task<string?> CreateStudentAsync(string fullName, string username, string password)
        {
            fullName = (fullName ?? "").Trim();
            username = (username ?? "").Trim();
            if (fullName == "") return "Student name is required.";
            if (username.Length < 4 || username.Contains(' ')) return "Username must be at least 4 characters with no spaces.";
            if ((password ?? "").Length < 6) return "Password must be at least 6 characters.";

            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync(
                    @"INSERT dbo.Users (Username, FullName, PasswordHash, Role, Status)
                      VALUES (@username, @fullName, @hash, 'Student', 'Pending')",
                    new { username, fullName, hash = _auth.HashPassword(username, password!) });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That username is already taken."); }
        }

        public async Task<string?> UpdateStudentAsync(int userId, string fullName, string username, string? newPassword)
        {
            fullName = (fullName ?? "").Trim();
            username = (username ?? "").Trim();
            if (fullName == "") return "Student name is required.";
            if (username.Length < 4 || username.Contains(' ')) return "Username must be at least 4 characters with no spaces.";
            if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 6) return "Password must be at least 6 characters.";

            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("UPDATE dbo.Users SET Username = @username, FullName = @fullName WHERE UserId = @userId AND Role = 'Student'",
                    new { username, fullName, userId });
                if (!string.IsNullOrEmpty(newPassword))
                    await db.ExecuteAsync("UPDATE dbo.Users SET PasswordHash = @hash WHERE UserId = @userId AND Role = 'Student'",
                        new { hash = _auth.HashPassword(username, newPassword), userId });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That username is already taken."); }
        }

        public async Task SetStatusAsync(int userId, string status)
        {
            if (status != "Active" && status != "Declined" && status != "Pending" && status != "Inactive") return;
            await using var db = _db.Create();
            await db.ExecuteAsync("UPDATE dbo.Users SET Status = @status WHERE UserId = @userId AND Role = 'Student'", new { status, userId });
        }

        public async Task<string?> DeleteAsync(int userId)
        {
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("DELETE FROM dbo.Users WHERE UserId = @userId AND Role = 'Student'", new { userId });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, inUse: "This account is linked to a student record, so it cannot be deleted. Decline it instead."); }
        }
    }
}
