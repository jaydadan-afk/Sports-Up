using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class RegistrationService : IRegistrationService
    {
        private readonly DatabaseConnection _db;
        public RegistrationService(DatabaseConnection db) => _db = db;

        public async Task<List<Registration>> GetAsync(int? houseId = null, IReadOnlyCollection<int>? sportIds = null)
        {
            // a coordinator with no sports sees nothing
            if (sportIds is not null && sportIds.Count == 0) return new List<Registration>();

            var sql = @"
                SELECT r.RegistrationId, r.StudentId, r.SportId, r.Category, r.Status, r.RegisteredAt, r.ReviewedAt,
                       s.StudentNumber, s.FirstName + ' ' + s.LastName AS StudentName,
                       ISNULL(h.Name, '') AS HouseName, sp.Name AS SportName
                FROM dbo.Registrations r
                JOIN dbo.Students s  ON s.Id = r.StudentId
                JOIN dbo.Sports   sp ON sp.SportId = r.SportId
                LEFT JOIN dbo.Houses h ON h.HouseId = s.HouseId
                WHERE (@houseId IS NULL OR s.HouseId = @houseId)"
                + (sportIds is null ? "" : " AND r.SportId IN @sportIds")
                + " ORDER BY r.RegisteredAt DESC";

            await using var db = _db.Create();
            return (await db.QueryAsync<Registration>(sql, new { houseId, sportIds })).ToList();
        }

        public async Task<string?> CreateAsync(Registration r)
        {
            try
            {
                await using var db = _db.Create();
                r.RegistrationId = await db.ExecuteScalarAsync<int>(
                    @"INSERT dbo.Registrations (StudentId, SportId, Category, Status)
                      OUTPUT INSERTED.RegistrationId VALUES (@StudentId, @SportId, @Category, 'Pending')", r);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That student is already registered for this sport."); }
        }

        public async Task<string?> UpdateAsync(int registrationId, int sportId, string category)
        {
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("UPDATE dbo.Registrations SET SportId = @sportId, Category = @category WHERE RegistrationId = @registrationId",
                    new { sportId, category, registrationId });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That student is already registered for this sport."); }
        }

        public async Task SetStatusAsync(int registrationId, string status)
        {
            await using var db = _db.Create();
            await db.ExecuteAsync("UPDATE dbo.Registrations SET Status = @status, ReviewedAt = SYSDATETIME() WHERE RegistrationId = @registrationId",
                new { status, registrationId });
        }

        public async Task DeleteAsync(int registrationId)
        {
            await using var db = _db.Create();
            await db.ExecuteAsync("DELETE FROM dbo.Registrations WHERE RegistrationId = @registrationId", new { registrationId });
        }
    }
}
