using Dapper;
using Microsoft.AspNetCore.Identity;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private static readonly PasswordHasher<string> Hasher = new();
        private readonly DatabaseConnection _db;
        private readonly IConfiguration _config;

        public AuthService(DatabaseConnection db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private class UserRow
        {
            public int UserId { get; set; }
            public string Username { get; set; } = "";
            public string PasswordHash { get; set; } = "";
            public string Role { get; set; } = "";
            public string Status { get; set; } = "";
        }

        private class CoordRow
        {
            public int CoordinatorId { get; set; }
            public string Name { get; set; } = "";
            public string Status { get; set; } = "";
        }

        public string HashPassword(string username, string password) => Hasher.HashPassword(username, password);

        public async Task<AuthResult> LoginAsync(string username, string password)
        {
            const string fail = "Incorrect username or password.";
            username = (username ?? "").Trim();
            if (username == "" || string.IsNullOrEmpty(password))
                return new AuthResult { Message = fail };

            try
            {
                await using var db = _db.Create();
                var user = await db.QuerySingleOrDefaultAsync<UserRow>(
                    "SELECT TOP 1 UserId, Username, PasswordHash, Role, Status FROM dbo.Users WHERE Username = @username",
                    new { username });

                if (user is null) return new AuthResult { Message = fail };

                var stored = (user.PasswordHash ?? "").Trim();
                var ok = false;
                var upgrade = false;

                try
                {
                    var check = Hasher.VerifyHashedPassword(user.Username, stored, password);
                    ok = check != PasswordVerificationResult.Failed;
                    upgrade = check == PasswordVerificationResult.SuccessRehashNeeded;
                }
                catch (FormatException)
                {
                    // not a hash: an old row that still holds the password as plain text
                    ok = stored == password;
                    upgrade = ok;
                }

                if (!ok) return new AuthResult { Message = fail };

                // Students must be approved by the Admin first; their row exists from the moment they register.
                if (user.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                    return new AuthResult { Message = "Your account is waiting for Admin approval. You can sign in once it is approved." };
                if (user.Status.Equals("Declined", StringComparison.OrdinalIgnoreCase))
                    return new AuthResult { Message = "Your registration was declined. Please contact the Admin." };
                if (!user.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                    return new AuthResult { Message = "Your account is not active. Please contact the Admin." };

                if (upgrade)
                {
                    await db.ExecuteAsync("UPDATE dbo.Users SET PasswordHash = @hash WHERE UserId = @id",
                        new { hash = Hasher.HashPassword(user.Username, password), id = user.UserId });
                }

                var session = new SessionUser
                {
                    UserId = user.UserId,
                    Username = user.Username,
                    Role = user.Role.Trim(),
                    DisplayName = user.Username
                };

                if (session.Role.Equals(Roles.Coordinator, StringComparison.OrdinalIgnoreCase))
                {
                    session.Role = Roles.Coordinator;
                    var coord = await db.QuerySingleOrDefaultAsync<CoordRow>(
                        "SELECT CoordinatorId, Name, Status FROM dbo.SportsCoordinators WHERE UserId = @id",
                        new { id = user.UserId });

                    if (coord is null)
                        return new AuthResult { Message = "This account has no coordinator profile yet. Please contact the admin." };
                    if (coord.Status != "Active")
                        return new AuthResult { Message = "Your coordinator account is inactive. Please contact the admin." };

                    session.CoordinatorId = coord.CoordinatorId;
                    session.DisplayName = coord.Name;
                }
                else if (session.Role.Equals(Roles.Admin, StringComparison.OrdinalIgnoreCase))
                {
                    session.Role = Roles.Admin;
                    session.DisplayName = "Admin";
                }
                else
                {
                    session.Role = Roles.Student;
                }

                return new AuthResult { Success = true, User = session };
            }
            catch (Exception ex)
            {
                return new AuthResult { Message = "Could not reach the database: " + ex.Message };
            }
        }

        public async Task EnsureAdminAsync()
        {
            await using var db = _db.Create();
            var exists = await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Users WHERE Role = 'Admin'");
            if (exists > 0) return;

            // Change these in appsettings.json ("Seed:AdminUsername" / "Seed:AdminPassword") before going live.
            var username = _config["Seed:AdminUsername"] ?? "admin";
            var password = _config["Seed:AdminPassword"] ?? "Admin@123";

            await db.ExecuteAsync(
                "INSERT dbo.Users (Username, Email, PasswordHash, Role, Status) VALUES (@username, NULL, @hash, 'Admin', 'Active')",
                new { username, hash = Hasher.HashPassword(username, password) });
        }

        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            await using var db = _db.Create();
            var user = await db.QuerySingleOrDefaultAsync<UserRow>(
                "SELECT UserId, Username, PasswordHash, Role, Status FROM dbo.Users WHERE UserId = @userId", new { userId });
            if (user is null) return false;

            var ok = false;
            try { ok = Hasher.VerifyHashedPassword(user.Username, user.PasswordHash.Trim(), currentPassword) != PasswordVerificationResult.Failed; }
            catch (FormatException) { ok = user.PasswordHash.Trim() == currentPassword; }
            if (!ok) return false;

            await db.ExecuteAsync("UPDATE dbo.Users SET PasswordHash = @hash WHERE UserId = @userId",
                new { hash = Hasher.HashPassword(user.Username, newPassword), userId });
            return true;
        }
    }
}
