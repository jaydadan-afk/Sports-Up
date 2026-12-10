using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IAnnouncementService
    {
        /// <summary>Raised after any change, so open pages (admin review, calendar) can refresh.</summary>
        event Action? Changed;

        Task<List<CoordinatorAnnouncement>> GetAllAsync();

        /// <summary>
        /// Approved announcements that have an event date. These appear on the Match Schedules calendar.
        /// Pass a house to get only that house's events (for students). Leave it empty for all houses (admin).
        /// </summary>
        Task<List<CoordinatorAnnouncement>> GetCalendarEventsAsync(string? house = null);

        /// <summary>Approved announcements for ONE house. This is what the students of that house see.</summary>
        Task<List<CoordinatorAnnouncement>> GetPublishedForHouseAsync(string house);

        /// <summary>A coordinator sends a new announcement. It is saved as "Pending review".</summary>
        Task SubmitAsync(CoordinatorAnnouncement a);

        /// <summary>A coordinator edits an announcement and sends it again. It goes back to "Pending review".</summary>
        Task ResubmitAsync(CoordinatorAnnouncement a);

        /// <summary>Admin decision: Approved, Changes requested, or back to Pending review.</summary>
        Task SetStatusAsync(int id, string status, string? feedback = null);

        Task DeleteAsync(int id);

        /// <summary>Returns the title of an approved event that uses the same venue at an overlapping time, or null.</summary>
        Task<string?> FindVenueConflictAsync(CoordinatorAnnouncement a);
    }
}