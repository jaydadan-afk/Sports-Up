using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IRegistrationService
    {
        /// <summary>Admin passes nothing (sees all). A coordinator passes their house and sports.</summary>
        Task<List<Registration>> GetAsync(int? houseId = null, IReadOnlyCollection<int>? sportIds = null);
        Task<string?> CreateAsync(Registration registration);
        /// <summary>Moves a registration to another sport / category. Returns an error message, or null.</summary>
        Task<string?> UpdateAsync(int registrationId, int sportId, string category);
        Task SetStatusAsync(int registrationId, string status);           // Approved or Declined
        Task DeleteAsync(int registrationId);
    }
}
