using Dapper;
using Microsoft.AspNetCore.Identity;
using SportsUp.Models;

namespace SportsUp.Data
{
    /// <summary>
    /// Creates the demo student login on startup (passwords must be hashed by the app, so this
    /// cannot live in the SQL script). Does nothing if they already exist.
    /// </summary>
    public class DbSeeder(DatabaseConnection db, IPasswordHasher<User> hasher, ILogger<DbSeeder> log)
    {
        public async Task SeedAsync()
        {
            try
            {
                await using var conn = db.Create();

                var juanId = await EnsureUserAsync(conn, "juan.delacruz", "juan.delacruz@sportsup.edu.ph", "Student@123", "Student");

                await conn.ExecuteAsync(
                    "UPDATE Students SET UserId = @UserId WHERE StudentId = '202310456' AND UserId IS NULL",
                    new { UserId = juanId });
            }
            catch (Exception ex)
            {
                log.LogWarning("Demo student account was not created. Did you run Database/SportsUp.sql and set the connection string? {Message}", ex.Message);
            }
        }

        private async Task<int> EnsureUserAsync(Microsoft.Data.SqlClient.SqlConnection conn, string username, string email, string password, string role)
        {
            var existing = await conn.QuerySingleOrDefaultAsync<int?>("SELECT Id FROM Users WHERE Email = @Email", new { Email = email });
            if (existing.HasValue) return existing.Value;

            var user = new User { Username = username, Email = email, Role = role };
            var hash = hasher.HashPassword(user, password);

            return await conn.ExecuteScalarAsync<int>(
                "INSERT INTO Users (Username, Email, PasswordHash, Role) OUTPUT INSERTED.Id VALUES (@Username, @Email, @Hash, @Role)",
                new { Username = username, Email = email, Hash = hash, Role = role });
        }
    }
}
