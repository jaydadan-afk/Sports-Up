using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface ISportService
    {
        // categories
        Task<List<SportCategory>> GetCategoriesAsync();
        Task<string?> SaveCategoryAsync(SportCategory category);          // insert when CategoryId = 0, otherwise update
        Task<string?> DeleteCategoryAsync(int categoryId);

        // sports (the esports page uses the same table with Platform filled in)
        Task<List<Sport>> GetSportsAsync(bool activeOnly = false);
        Task<string?> SaveSportAsync(Sport sport);                        // insert when SportId = 0, otherwise update
        Task<string?> DeleteSportAsync(int sportId);
    }
}
