using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IHouseService
    {
        Task<List<House>> GetAllAsync(bool activeOnly = false);
        Task<House?> GetAsync(int houseId);
        Task<string?> CreateAsync(House house);
        Task<string?> UpdateAsync(House house);
        /// <summary>Returns an error message when the house is still used by students, matches or coordinators.</summary>
        Task<string?> DeleteAsync(int houseId);
    }
}
