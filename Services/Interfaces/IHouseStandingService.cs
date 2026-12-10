using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IHouseStandingService
    {
        /// <summary>All active houses ranked 1st to last by placement points from confirmed results.</summary>
        Task<List<HouseStanding>> GetOverallAsync();

        /// <summary>Each sport's table: houses placed 1st, 2nd, ... from their confirmed matches in that sport.</summary>
        Task<List<SportStanding>> GetSportStandingsAsync();

        /// <summary>Points for 1st to 5th place, from the scoring rules in settings.</summary>
        Task<int[]> GetPlacePointsAsync();

        /// <summary>When the Admin last confirmed a result, or null when none yet.</summary>
        Task<DateTime?> GetLastUpdatedAsync();

        // manual placements (kept for sports that are not played as matches, such as chess or poster making)
        Task<List<SportPlacement>> GetPlacementsAsync(int sportId);
        Task SavePlacementsAsync(int sportId, IEnumerable<SportPlacement> placements);
    }
}
