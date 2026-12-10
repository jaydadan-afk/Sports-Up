using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface ISportsCoordinatorService
    {
        Task<List<SportsCoordinator>> GetAllAsync();
        Task<CoordinatorProfile?> GetProfileAsync(int coordinatorId);

        /// <summary>Creates the login account, the coordinator and the sport assignments together. Returns an error message, or null when it worked.</summary>
        Task<string?> CreateAsync(SportsCoordinator coordinator, string password);

        /// <summary>Updates the coordinator, the username and the sports. Pass a password only to change it. Returns an error message, or null.</summary>
        Task<string?> UpdateAsync(SportsCoordinator coordinator, string? newPassword);

        Task<string?> SetStatusAsync(int coordinatorId, string status);

        /// <summary>The coordinator edits their own name and email.</summary>
        Task UpdateOwnProfileAsync(int coordinatorId, string name, string email);
    }
}
