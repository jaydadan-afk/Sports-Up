using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IMatchScheduleService
    {
        Task<List<MatchSchedule>> GetAsync(IReadOnlyCollection<int>? sportIds = null);
        Task<string?> SaveAsync(MatchSchedule match);                     // insert when MatchId = 0, otherwise update
        Task DeleteAsync(int matchId);

        /// <summary>The next free game number for a sport (the highest one plus 1).</summary>
        Task<int> GetNextGameNoAsync(int sportId);

        /// <summary>Finds (or creates, as Completed) the schedule row for a published calendar event so a result can be recorded for it.</summary>
        Task<(int MatchId, string? Error)> EnsureMatchAsync(string sport, string home, string away, DateTime date,
                                                           TimeSpan start, TimeSpan? end, string? venue, string? category);
    }
}