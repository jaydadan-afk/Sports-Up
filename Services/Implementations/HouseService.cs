using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class HouseService : IHouseService
    {
        private readonly DatabaseConnection _db;
        public HouseService(DatabaseConnection db) => _db = db;

        private const string Columns = "HouseId, Name, Color, LogoUrl, Status";

        public async Task<List<House>> GetAllAsync(bool activeOnly = false)
        {
            await using var db = _db.Create();
            var sql = $"SELECT {Columns} FROM dbo.Houses"
                      + (activeOnly ? " WHERE Status = 'Active'" : "") + " ORDER BY Name";
            return (await db.QueryAsync<House>(sql)).ToList();
        }

        public async Task<House?> GetAsync(int houseId)
        {
            await using var db = _db.Create();
            return await db.QuerySingleOrDefaultAsync<House>(
                $"SELECT {Columns} FROM dbo.Houses WHERE HouseId = @houseId", new { houseId });
        }

        public async Task<string?> CreateAsync(House house)
        {
            if (string.IsNullOrWhiteSpace(house.Name)) return "House name is required.";
            try
            {
                await using var db = _db.Create();
                house.HouseId = await db.ExecuteScalarAsync<int>(
                    @"INSERT dbo.Houses (Name, Color, LogoUrl, Status)
                      OUTPUT INSERTED.HouseId
                      VALUES (@Name, @Color, @LogoUrl, @Status)", house);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "A house with that name already exists."); }
        }

        public async Task<string?> UpdateAsync(House house)
        {
            if (string.IsNullOrWhiteSpace(house.Name)) return "House name is required.";
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync(
                    @"UPDATE dbo.Houses
                      SET Name = @Name, Color = @Color, LogoUrl = @LogoUrl, Status = @Status
                      WHERE HouseId = @HouseId", house);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "A house with that name already exists."); }
        }

        public async Task<string?> DeleteAsync(int houseId)
        {
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("DELETE FROM dbo.Houses WHERE HouseId = @houseId", new { houseId });
                return null;
            }
            catch (SqlException ex)
            {
                return SqlErrors.Describe(ex, inUse: "This house still has students, coordinators or matches. Set it to Inactive instead.");
            }
        }
    }
}