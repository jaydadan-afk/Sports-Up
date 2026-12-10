using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class AnnouncementService : IAnnouncementService
    {
        private readonly string _connectionString;

        public event Action? Changed;

        public AnnouncementService(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection is missing in appsettings.json.");
        }

        private const string SelectSql = @"
            SELECT Id, Title, Body, Sport, Coordinator, House, Audience, Status, Feedback,
                   CreatedAt AS Date,
                   EventDate, StartTime, EndTime, Venue, Category, EventType, Home, Away
            FROM dbo.CoordinatorAnnouncements";

        public async Task<List<CoordinatorAnnouncement>> GetAllAsync()
        {
            await using var db = new SqlConnection(_connectionString);
            return (await db.QueryAsync<CoordinatorAnnouncement>(SelectSql + " ORDER BY CreatedAt DESC")).ToList();
        }

        public async Task<List<CoordinatorAnnouncement>> GetCalendarEventsAsync(string? house = null)
        {
            const string where = @"
                WHERE Status = 'Approved' AND EventDate IS NOT NULL
                  AND (@house IS NULL OR House = @house)
                ORDER BY EventDate, StartTime";

            await using var db = new SqlConnection(_connectionString);
            return (await db.QueryAsync<CoordinatorAnnouncement>(SelectSql + where, new { house })).ToList();
        }

        public async Task<List<CoordinatorAnnouncement>> GetPublishedForHouseAsync(string house)
        {
            const string where = " WHERE Status = 'Approved' AND House = @house ORDER BY CreatedAt DESC";

            await using var db = new SqlConnection(_connectionString);
            return (await db.QueryAsync<CoordinatorAnnouncement>(SelectSql + where, new { house })).ToList();
        }

        public async Task SubmitAsync(CoordinatorAnnouncement a)
        {
            const string sql = @"
                INSERT INTO dbo.CoordinatorAnnouncements
                    (Title, Body, Sport, Coordinator, House, Audience, Status,
                     EventDate, StartTime, EndTime, Venue, Category, EventType, Home, Away)
                VALUES
                    (@Title, @Body, @Sport, @Coordinator, @House, @Audience, 'Pending review',
                     @EventDate, @StartTime, @EndTime, @Venue, @Category, @EventType, @Home, @Away)";

            await using var db = new SqlConnection(_connectionString);
            await db.ExecuteAsync(sql, a);
            RaiseChanged();
        }

        public async Task ResubmitAsync(CoordinatorAnnouncement a)
        {
            // only announcements that are not published yet can be edited
            const string sql = @"
                UPDATE dbo.CoordinatorAnnouncements
                SET Title = @Title, Body = @Body, Sport = @Sport, Audience = @Audience,
                    EventDate = @EventDate, StartTime = @StartTime, EndTime = @EndTime,
                    Venue = @Venue, Category = @Category, EventType = @EventType,
                    Home = @Home, Away = @Away,
                    Status = 'Pending review', Feedback = NULL
                WHERE Id = @Id AND Status <> 'Approved'";

            await using var db = new SqlConnection(_connectionString);
            await db.ExecuteAsync(sql, a);
            RaiseChanged();
        }

        public async Task SetStatusAsync(int id, string status, string? feedback = null)
        {
            const string sql = "UPDATE dbo.CoordinatorAnnouncements SET Status = @status, Feedback = @feedback WHERE Id = @id";

            await using var db = new SqlConnection(_connectionString);
            await db.ExecuteAsync(sql, new { id, status, feedback });
            RaiseChanged();
        }

        public async Task DeleteAsync(int id)
        {
            await using var db = new SqlConnection(_connectionString);
            await db.ExecuteAsync("DELETE FROM dbo.CoordinatorAnnouncements WHERE Id = @id", new { id });
            RaiseChanged();
        }

        public async Task<string?> FindVenueConflictAsync(CoordinatorAnnouncement a)
        {
            if (!a.HasEvent || a.StartTime is null || a.EndTime is null || string.IsNullOrEmpty(a.Venue))
                return null;

            const string sql = @"
                SELECT TOP 1 Title
                FROM dbo.CoordinatorAnnouncements
                WHERE Status = 'Approved'
                  AND Id <> @Id
                  AND EventDate = @EventDate
                  AND Venue = @Venue
                  AND StartTime < @EndTime
                  AND EndTime > @StartTime";

            await using var db = new SqlConnection(_connectionString);
            return await db.QueryFirstOrDefaultAsync<string>(sql, new
            {
                a.Id,
                a.EventDate,
                a.Venue,
                a.StartTime,
                a.EndTime
            });
        }

        private void RaiseChanged()
        {
            var handlers = Changed?.GetInvocationList();
            if (handlers is null) return;

            foreach (var h in handlers)
            {
                try { ((Action)h)(); } catch { /* a closed page must not break the others */ }
            }
        }
    }
}