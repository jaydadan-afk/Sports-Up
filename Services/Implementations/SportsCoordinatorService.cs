using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class SportsCoordinatorService : ISportsCoordinatorService
    {
        private readonly DatabaseConnection _db;
        private readonly IAuthService _auth;

        public SportsCoordinatorService(DatabaseConnection db, IAuthService auth)
        {
            _db = db;
            _auth = auth;
        }

        private const string SelectSql = @"
            SELECT c.CoordinatorId, c.UserId, c.Name, ISNULL(c.Email, '') AS Email, c.HouseId, c.Status,
                   u.Username, h.Name AS HouseName
            FROM dbo.SportsCoordinators c
            JOIN dbo.Users  u ON u.UserId  = c.UserId
            JOIN dbo.Houses h ON h.HouseId = c.HouseId";

        public async Task<List<SportsCoordinator>> GetAllAsync()
        {
            await using var db = _db.Create();
            var list = (await db.QueryAsync<SportsCoordinator>(SelectSql + " ORDER BY c.Name")).ToList();

            var links = (await db.QueryAsync<(int CoordinatorId, int SportId, string Name)>(@"
                SELECT cs.CoordinatorId, s.SportId, s.Name
                FROM dbo.CoordinatorSports cs JOIN dbo.Sports s ON s.SportId = cs.SportId
                ORDER BY s.Name")).ToList();

            foreach (var c in list)
            {
                var mine = links.Where(l => l.CoordinatorId == c.CoordinatorId).ToList();
                c.SportIds = mine.Select(l => l.SportId).ToList();
                c.SportNames = mine.Select(l => l.Name).ToList();
            }
            return list;
        }

        public async Task<CoordinatorProfile?> GetProfileAsync(int coordinatorId)
        {
            await using var db = _db.Create();
            var c = await db.QuerySingleOrDefaultAsync<CoordinatorProfile>(
                SelectSql + " WHERE c.CoordinatorId = @coordinatorId", new { coordinatorId });
            if (c is null) return null;

            c.Sports = (await db.QueryAsync<Sport>(@"
                SELECT s.SportId, s.Name, s.CategoryId, s.Format, s.Platform, s.Status, cat.Name AS CategoryName
                FROM dbo.CoordinatorSports cs
                JOIN dbo.Sports s ON s.SportId = cs.SportId
                JOIN dbo.SportCategories cat ON cat.CategoryId = s.CategoryId
                WHERE cs.CoordinatorId = @coordinatorId
                ORDER BY s.Name", new { coordinatorId })).ToList();
            return c;
        }

        public async Task<string?> CreateAsync(SportsCoordinator c, string password)
        {
            var problem = Validate(c, password, isNew: true);
            if (problem is not null) return problem;

            try
            {
                await using var db = _db.Create();
                await db.OpenAsync();
                await using var tx = await db.BeginTransactionAsync();

                if (await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Users WHERE Username = @Username", new { c.Username }, tx) > 0)
                    return "That username is already taken.";
                if (c.Status == "Active" && await HouseHasActiveAsync(db, tx, c.HouseId, null))
                    return "That house already has an active coordinator. Deactivate them first.";

                var userId = await db.ExecuteScalarAsync<int>(
                    @"INSERT dbo.Users (Username, Email, PasswordHash, Role, Status)
                      OUTPUT INSERTED.UserId
                      VALUES (@Username, @Email, @hash, 'SportsCoordinator', 'Active')",
                    new { c.Username, Email = c.Email == "" ? null : c.Email, hash = _auth.HashPassword(c.Username, password) }, tx);

                c.UserId = userId;
                c.CoordinatorId = await db.ExecuteScalarAsync<int>(
                    @"INSERT dbo.SportsCoordinators (UserId, Name, Email, HouseId, Status)
                      OUTPUT INSERTED.CoordinatorId
                      VALUES (@UserId, @Name, @Email, @HouseId, @Status)",
                    new { c.UserId, c.Name, Email = c.Email == "" ? null : c.Email, c.HouseId, c.Status }, tx);

                await SaveSportsAsync(db, tx, c.CoordinatorId, c.SportIds);
                await tx.CommitAsync();
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That username or house is already used."); }
        }

        public async Task<string?> UpdateAsync(SportsCoordinator c, string? newPassword)
        {
            var problem = Validate(c, newPassword, isNew: false);
            if (problem is not null) return problem;

            try
            {
                await using var db = _db.Create();
                await db.OpenAsync();
                await using var tx = await db.BeginTransactionAsync();

                var userId = await db.ExecuteScalarAsync<int?>(
                    "SELECT UserId FROM dbo.SportsCoordinators WHERE CoordinatorId = @CoordinatorId", new { c.CoordinatorId }, tx);
                if (userId is null) return "That coordinator no longer exists.";

                if (await db.ExecuteScalarAsync<int>(
                        "SELECT COUNT(1) FROM dbo.Users WHERE Username = @Username AND UserId <> @userId", new { c.Username, userId }, tx) > 0)
                    return "That username is already taken.";
                if (c.Status == "Active" && await HouseHasActiveAsync(db, tx, c.HouseId, c.CoordinatorId))
                    return "That house already has an active coordinator. Deactivate them first.";

                await db.ExecuteAsync("UPDATE dbo.Users SET Username = @Username, Email = @Email WHERE UserId = @userId",
                    new { c.Username, Email = c.Email == "" ? null : c.Email, userId }, tx);

                if (!string.IsNullOrEmpty(newPassword))
                    await db.ExecuteAsync("UPDATE dbo.Users SET PasswordHash = @hash WHERE UserId = @userId",
                        new { hash = _auth.HashPassword(c.Username, newPassword), userId }, tx);

                await db.ExecuteAsync(
                    @"UPDATE dbo.SportsCoordinators
                      SET Name = @Name, Email = @Email, HouseId = @HouseId, Status = @Status
                      WHERE CoordinatorId = @CoordinatorId",
                    new { c.Name, Email = c.Email == "" ? null : c.Email, c.HouseId, c.Status, c.CoordinatorId }, tx);

                await db.ExecuteAsync("DELETE FROM dbo.CoordinatorSports WHERE CoordinatorId = @CoordinatorId", new { c.CoordinatorId }, tx);
                await SaveSportsAsync(db, tx, c.CoordinatorId, c.SportIds);

                await tx.CommitAsync();
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That username or house is already used."); }
        }

        public async Task<string?> SetStatusAsync(int coordinatorId, string status)
        {
            try
            {
                await using var db = _db.Create();
                if (status == "Active")
                {
                    var houseId = await db.ExecuteScalarAsync<int>(
                        "SELECT HouseId FROM dbo.SportsCoordinators WHERE CoordinatorId = @coordinatorId", new { coordinatorId });
                    var taken = await db.ExecuteScalarAsync<int>(
                        "SELECT COUNT(1) FROM dbo.SportsCoordinators WHERE HouseId = @houseId AND Status = 'Active' AND CoordinatorId <> @coordinatorId",
                        new { houseId, coordinatorId });
                    if (taken > 0) return "That house already has an active coordinator.";
                }
                await db.ExecuteAsync("UPDATE dbo.SportsCoordinators SET Status = @status WHERE CoordinatorId = @coordinatorId",
                    new { status, coordinatorId });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex); }
        }

        public async Task UpdateOwnProfileAsync(int coordinatorId, string name, string email)
        {
            await using var db = _db.Create();
            await db.OpenAsync();
            await using var tx = await db.BeginTransactionAsync();
            var e = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            await db.ExecuteAsync("UPDATE dbo.SportsCoordinators SET Name = @name, Email = @e WHERE CoordinatorId = @coordinatorId",
                new { name = name.Trim(), e, coordinatorId }, tx);
            await db.ExecuteAsync(
                "UPDATE dbo.Users SET Email = @e WHERE UserId = (SELECT UserId FROM dbo.SportsCoordinators WHERE CoordinatorId = @coordinatorId)",
                new { e, coordinatorId }, tx);
            await tx.CommitAsync();
        }

        // ---------- helpers ----------
        private static string? Validate(SportsCoordinator c, string? password, bool isNew)
        {
            c.Name = (c.Name ?? "").Trim();
            c.Username = (c.Username ?? "").Trim();
            c.Email = (c.Email ?? "").Trim();

            if (c.Name == "") return "Full name is required.";
            if (c.Username.Length < 4 || c.Username.Contains(' ')) return "Username must be at least 4 characters with no spaces.";
            if (c.HouseId == 0) return "Choose a house.";
            if (c.SportIds.Count == 0) return "Choose at least one sport.";
            if (isNew && (password ?? "").Length < 6) return "Password must be at least 6 characters.";
            if (!isNew && !string.IsNullOrEmpty(password) && password.Length < 6) return "Password must be at least 6 characters.";
            return null;
        }

        private static async Task<bool> HouseHasActiveAsync(SqlConnection db, System.Data.Common.DbTransaction tx, int houseId, int? exceptCoordinatorId)
        {
            return await db.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1) FROM dbo.SportsCoordinators
                  WHERE HouseId = @houseId AND Status = 'Active' AND (@except IS NULL OR CoordinatorId <> @except)",
                new { houseId, except = exceptCoordinatorId }, tx) > 0;
        }

        private static async Task SaveSportsAsync(SqlConnection db, System.Data.Common.DbTransaction tx, int coordinatorId, IEnumerable<int> sportIds)
        {
            foreach (var sportId in sportIds.Distinct())
                await db.ExecuteAsync("INSERT dbo.CoordinatorSports (CoordinatorId, SportId) VALUES (@coordinatorId, @sportId)",
                    new { coordinatorId, sportId }, tx);
        }
    }
}
