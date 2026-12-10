using Dapper;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class SettingsService : ISettingsService
    {
        private readonly DatabaseConnection _db;
        public SettingsService(DatabaseConnection db) => _db = db;

        public async Task<Dictionary<string, string?>> GetAllAsync()
        {
            await using var db = _db.Create();
            var rows = await db.QueryAsync<SystemSetting>("SELECT SettingKey, SettingValue FROM dbo.SystemSettings");
            return rows.ToDictionary(r => r.SettingKey, r => r.SettingValue);
        }

        public async Task<string?> GetAsync(string key, string? fallback = null)
        {
            await using var db = _db.Create();
            var value = await db.QuerySingleOrDefaultAsync<string?>(
                "SELECT SettingValue FROM dbo.SystemSettings WHERE SettingKey = @key", new { key });
            return value ?? fallback;
        }

        public async Task SetAsync(string key, string? value)
        {
            await using var db = _db.Create();
            await db.ExecuteAsync(@"
                MERGE dbo.SystemSettings AS t
                USING (SELECT @key AS SettingKey, @value AS SettingValue) AS s ON t.SettingKey = s.SettingKey
                WHEN MATCHED THEN UPDATE SET SettingValue = s.SettingValue
                WHEN NOT MATCHED THEN INSERT (SettingKey, SettingValue) VALUES (s.SettingKey, s.SettingValue);",
                new { key, value });
        }
    }
}
