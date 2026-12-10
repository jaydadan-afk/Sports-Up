using Dapper;
using Microsoft.AspNetCore.Identity;
using SportsUp.Data;
using SportsUp.DTOs;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class AuthService(DatabaseConnection db, TokenServices tokens, IPasswordHasher<User> hasher) : IAuthService
    {
        public class LoginRow
        {
            public int Id { get; set; }
            public string Username { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string PasswordHash { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public int? StudentRecordId { get; set; }
            public string? StudentName { get; set; }
        }

        public async Task<LoginResponseDTO?> LoginAsync(LoginRequestDTO request)
        {
            const string sql = @"
                SELECT u.Id, u.Username, u.Email, u.PasswordHash, u.Role,
                       s.Id AS StudentRecordId,
                       CONCAT(s.FirstName, ' ', s.LastName) AS StudentName
                FROM Users u
                LEFT JOIN Students s ON s.UserId = u.Id
                WHERE u.Email = @Email";

            await using var conn = db.Create();
            var row = await conn.QuerySingleOrDefaultAsync<LoginRow>(sql, new { Email = request.Email.Trim() });
            if (row is null) return null;

            var user = new User { Id = row.Id, Username = row.Username, Email = row.Email, PasswordHash = row.PasswordHash, Role = row.Role };
            var check = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (check == PasswordVerificationResult.Failed) return null;

            var fullName = string.IsNullOrWhiteSpace(row.StudentName) ? row.Username : row.StudentName!;
            var (token, expires) = tokens.CreateToken(user, fullName, row.StudentRecordId);

            return new LoginResponseDTO
            {
                Token = token,
                ExpiresAt = expires,
                Role = user.Role,
                Username = user.Username,
                FullName = fullName,
                Email = user.Email,
                StudentId = row.StudentRecordId
            };
        }
    }
}
