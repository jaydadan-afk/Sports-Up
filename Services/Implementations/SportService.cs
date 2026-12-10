using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class SportService : ISportService
    {
        private readonly DatabaseConnection _db;
        public SportService(DatabaseConnection db) => _db = db;

        // ---------- categories ----------
        public async Task<List<SportCategory>> GetCategoriesAsync()
        {
            await using var db = _db.Create();
            return (await db.QueryAsync<SportCategory>(@"
                SELECT c.CategoryId, c.Name, c.Description, c.Status,
                       (SELECT COUNT(1) FROM dbo.Sports s WHERE s.CategoryId = c.CategoryId) AS SportCount
                FROM dbo.SportCategories c
                ORDER BY c.Name")).ToList();
        }

        public async Task<string?> SaveCategoryAsync(SportCategory c)
        {
            if (string.IsNullOrWhiteSpace(c.Name)) return "Category name is required.";
            try
            {
                await using var db = _db.Create();
                if (c.CategoryId == 0)
                    c.CategoryId = await db.ExecuteScalarAsync<int>(
                        @"INSERT dbo.SportCategories (Name, Description, Status)
                          OUTPUT INSERTED.CategoryId VALUES (@Name, @Description, @Status)", c);
                else
                    await db.ExecuteAsync(
                        "UPDATE dbo.SportCategories SET Name = @Name, Description = @Description, Status = @Status WHERE CategoryId = @CategoryId", c);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "A category with that name already exists."); }
        }

        public async Task<string?> DeleteCategoryAsync(int categoryId)
        {
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("DELETE FROM dbo.SportCategories WHERE CategoryId = @categoryId", new { categoryId });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, inUse: "Move or delete this category's sports first."); }
        }

        // ---------- sports ----------
        public async Task<List<Sport>> GetSportsAsync(bool activeOnly = false)
        {
            await using var db = _db.Create();
            var sql = @"SELECT s.SportId, s.Name, s.CategoryId, s.Format, s.Platform, s.Status, c.Name AS CategoryName
                        FROM dbo.Sports s JOIN dbo.SportCategories c ON c.CategoryId = s.CategoryId"
                      + (activeOnly ? " WHERE s.Status = 'Active'" : "") + " ORDER BY s.Name";
            return (await db.QueryAsync<Sport>(sql)).ToList();
        }

        public async Task<string?> SaveSportAsync(Sport s)
        {
            if (string.IsNullOrWhiteSpace(s.Name)) return "Sport name is required.";
            if (s.CategoryId == 0) return "Choose a category.";
            try
            {
                await using var db = _db.Create();
                if (s.SportId == 0)
                    s.SportId = await db.ExecuteScalarAsync<int>(
                        @"INSERT dbo.Sports (Name, CategoryId, Format, Platform, Status)
                          OUTPUT INSERTED.SportId VALUES (@Name, @CategoryId, @Format, @Platform, @Status)", s);
                else
                    await db.ExecuteAsync(
                        @"UPDATE dbo.Sports SET Name = @Name, CategoryId = @CategoryId, Format = @Format,
                                 Platform = @Platform, Status = @Status WHERE SportId = @SportId", s);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "A sport with that name already exists."); }
        }

        public async Task<string?> DeleteSportAsync(int sportId)
        {
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("DELETE FROM dbo.Sports WHERE SportId = @sportId", new { sportId });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, inUse: "This sport has registrations, matches or coordinators. Set it to Inactive instead."); }
        }
    }
}
