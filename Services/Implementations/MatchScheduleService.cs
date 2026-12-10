using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class MatchScheduleService : IMatchScheduleService
    {
        private readonly DatabaseConnection _db;
        public MatchScheduleService(DatabaseConnection db) => _db = db;

        public async Task<List<MatchSchedule>> GetAsync(IReadOnlyCollection<int>? sportIds = null)
        {
            if (sportIds is not null && sportIds.Count == 0) return new List<MatchSchedule>();

            // LEFT JOIN: a game whose team is not decided yet still shows, with its label ("TOP 1") as the name
            var sql = @"
                SELECT m.MatchId, m.SportId, m.HomeHouseId, m.AwayHouseId, m.HomeLabel, m.AwayLabel, m.GameNo,
                       m.MatchDate, m.StartTime, m.EndTime, m.Venue, m.Category, m.Status,
                       sp.Name AS SportName,
                       ISNULL(hh.Name, ISNULL(NULLIF(m.HomeLabel, ''), 'TBD')) AS HomeHouseName,
                       ISNULL(ah.Name, ISNULL(NULLIF(m.AwayLabel, ''), 'TBD')) AS AwayHouseName
                FROM dbo.MatchSchedules m
                JOIN dbo.Sports sp ON sp.SportId = m.SportId
                LEFT JOIN dbo.Houses hh ON hh.HouseId = m.HomeHouseId
                LEFT JOIN dbo.Houses ah ON ah.HouseId = m.AwayHouseId"
                + (sportIds is null ? "" : " WHERE m.SportId IN @sportIds")
                + " ORDER BY m.MatchDate, m.StartTime, m.GameNo";

            await using var db = _db.Create();
            return (await db.QueryAsync<MatchSchedule>(sql, new { sportIds })).ToList();
        }

        // the next free game number of a sport (Game 1, 2, 3 ...)
        public async Task<int> GetNextGameNoAsync(int sportId)
        {
            await using var db = _db.Create();
            var max = await db.ExecuteScalarAsync<int?>(
                "SELECT MAX(GameNo) FROM dbo.MatchSchedules WHERE SportId = @sportId", new { sportId });
            return (max ?? 0) + 1;
        }

        public async Task<string?> SaveAsync(MatchSchedule m)
        {
            if (m.SportId == 0) return "Choose a sport.";

            var homeSet = m.HomeHouseId is > 0;
            var awaySet = m.AwayHouseId is > 0;
            m.HomeHouseId = homeSet ? m.HomeHouseId : null;
            m.AwayHouseId = awaySet ? m.AwayHouseId : null;

            if (homeSet && awaySet && m.HomeHouseId == m.AwayHouseId) return "A house cannot play itself.";

            // a team that is not decided yet needs a label (for example TOP 1)
            var homeLabel = m.HomeLabel?.Trim();
            var awayLabel = m.AwayLabel?.Trim();
            if (!homeSet && string.IsNullOrEmpty(homeLabel)) return "Choose the home team, or type a label such as TOP 1.";
            if (!awaySet && string.IsNullOrEmpty(awayLabel)) return "Choose the away team, or type a label such as TOP 4.";
            m.HomeLabel = homeSet ? null : Clip(homeLabel, 30);
            m.AwayLabel = awaySet ? null : Clip(awayLabel, 30);

            if (m.EndTime is not null && m.EndTime <= m.StartTime) return "The end time must be after the start time.";

            m.Venue = string.IsNullOrWhiteSpace(m.Venue) ? null : Clip(m.Venue.Trim(), 80);
            m.Category = string.IsNullOrWhiteSpace(m.Category) ? null : Clip(m.Category.Trim(), 10);

            try
            {
                await using var db = _db.Create();

                if (m.Status != "Cancelled")
                {
                    var end = m.EndTime ?? m.StartTime.Add(TimeSpan.FromHours(1));
                    var date = m.MatchDate.Date;

                    // the same venue cannot host two games at overlapping times
                    if (m.Venue is not null)
                    {
                        var clash = await db.ExecuteScalarAsync<int>(@"
                            SELECT COUNT(1) FROM dbo.MatchSchedules
                            WHERE MatchId <> @MatchId AND MatchDate = @date AND Venue = @Venue AND Status <> 'Cancelled'
                              AND StartTime < @end AND ISNULL(EndTime, DATEADD(HOUR, 1, StartTime)) > @start",
                            new { m.MatchId, date, m.Venue, end, start = m.StartTime });
                        if (clash > 0) return "That venue is already booked at that time.";
                    }

                    // a house cannot play two games of the same sport at overlapping times
                    if (homeSet || awaySet)
                    {
                        var busy = await db.ExecuteScalarAsync<int>(@"
                            SELECT COUNT(1) FROM dbo.MatchSchedules
                            WHERE MatchId <> @MatchId AND SportId = @SportId AND MatchDate = @date AND Status <> 'Cancelled'
                              AND (HomeHouseId IN (@h, @a) OR AwayHouseId IN (@h, @a))
                              AND StartTime < @end AND ISNULL(EndTime, DATEADD(HOUR, 1, StartTime)) > @start",
                            new { m.MatchId, m.SportId, date, h = m.HomeHouseId, a = m.AwayHouseId, end, start = m.StartTime });
                        if (busy > 0) return "One of these houses already plays this sport at that time.";
                    }
                }

                if (m.MatchId == 0)
                    m.MatchId = await db.ExecuteScalarAsync<int>(
                        @"INSERT dbo.MatchSchedules (SportId, HomeHouseId, AwayHouseId, HomeLabel, AwayLabel, GameNo, MatchDate, StartTime, EndTime, Venue, Category, Status)
                          OUTPUT INSERTED.MatchId
                          VALUES (@SportId, @HomeHouseId, @AwayHouseId, @HomeLabel, @AwayLabel, @GameNo, @MatchDate, @StartTime, @EndTime, @Venue, @Category, @Status)", m);
                else
                    await db.ExecuteAsync(
                        @"UPDATE dbo.MatchSchedules
                          SET SportId = @SportId, HomeHouseId = @HomeHouseId, AwayHouseId = @AwayHouseId,
                              HomeLabel = @HomeLabel, AwayLabel = @AwayLabel, GameNo = @GameNo, MatchDate = @MatchDate,
                              StartTime = @StartTime, EndTime = @EndTime, Venue = @Venue, Category = @Category, Status = @Status
                          WHERE MatchId = @MatchId", m);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex); }
        }

        public async Task DeleteAsync(int matchId)
        {
            await using var db = _db.Create();
            await db.ExecuteAsync("DELETE FROM dbo.MatchSchedules WHERE MatchId = @matchId", new { matchId });
        }

        public async Task<(int MatchId, string? Error)> EnsureMatchAsync(string sport, string home, string away, DateTime date,
                                                                        TimeSpan start, TimeSpan? end, string? venue, string? category)
        {
            try
            {
                await using var db = _db.Create();
                var sportId = await db.ExecuteScalarAsync<int?>("SELECT SportId FROM dbo.Sports WHERE Name = @sport", new { sport = sport.Trim() });
                var homeId = await db.ExecuteScalarAsync<int?>("SELECT HouseId FROM dbo.Houses WHERE Name = @home", new { home = home.Trim() });
                var awayId = await db.ExecuteScalarAsync<int?>("SELECT HouseId FROM dbo.Houses WHERE Name = @away", new { away = away.Trim() });
                if (sportId is null) return (0, $"Sport \"{sport}\" was not found.");
                if (homeId is null || awayId is null) return (0, "Both teams must be existing houses.");

                var existing = await db.ExecuteScalarAsync<int?>(@"
                    SELECT TOP 1 MatchId FROM dbo.MatchSchedules
                    WHERE SportId = @sportId AND HomeHouseId = @homeId AND AwayHouseId = @awayId AND MatchDate = @date
                    ORDER BY MatchId", new { sportId, homeId, awayId, date = date.Date });
                if (existing is not null) return (existing.Value, null);

                var cat = string.IsNullOrWhiteSpace(category) ? null : Clip(category.Trim(), 10);
                var id = await db.ExecuteScalarAsync<int>(@"
                    INSERT dbo.MatchSchedules (SportId, HomeHouseId, AwayHouseId, MatchDate, StartTime, EndTime, Venue, Category, Status)
                    OUTPUT INSERTED.MatchId
                    VALUES (@sportId, @homeId, @awayId, @date, @start, @end, @venue, @cat, 'Completed')",
                    new { sportId, homeId, awayId, date = date.Date, start, end, venue, cat });
                return (id, null);
            }
            catch (SqlException ex) { return (0, SqlErrors.Describe(ex)); }
        }

        private static string? Clip(string? text, int max) =>
            text is null ? null : (text.Length > max ? text[..max] : text);
    }
}