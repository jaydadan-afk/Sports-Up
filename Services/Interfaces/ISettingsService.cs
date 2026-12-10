namespace SportsUp.Services.Interfaces
{
    public interface ISettingsService
    {
        Task<Dictionary<string, string?>> GetAllAsync();
        Task<string?> GetAsync(string key, string? fallback = null);
        Task SetAsync(string key, string? value);
    }
}
