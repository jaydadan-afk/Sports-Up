using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IMatchResultService
    {
        Task<List<MatchResult>> GetAsync(IReadOnlyCollection<int>? sportIds = null);

        /// <summary>A coordinator sends a score. It stays Pending until the admin confirms it.</summary>
        Task<string?> SubmitAsync(int matchId, int homeScore, int awayScore, int? coordinatorId, string? notes = null);

        /// <summary>Admin enters or corrects a result directly (it is confirmed at once).</summary>
        Task<string?> SaveAsConfirmedAsync(int matchId, int homeScore, int awayScore);

        Task ConfirmAsync(int resultId);
        /// <summary>Admin sends the result back to the coordinator to be corrected and submitted again.</summary>
        Task ReturnForRevisionAsync(int resultId, string? feedback);
        Task DeleteAsync(int resultId);
    }
}