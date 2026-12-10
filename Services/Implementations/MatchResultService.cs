using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class MatchResultService : IMatchResultService
    {
        private readonly DatabaseConnection _db;
        public MatchResultService(DatabaseConnection db) => _db = db;

        private sealed class MatchTeams
        {
            public int? HomeHouseId { get; set; }
            public int? AwayHouseId { get; set; }
        }

        private sealed class ExistingResult
        {
            public int ResultId { get; set; }
            public string Status { get; set; } = "";
        }

        public async Task<List<MatchResult>> GetAsync(IReadOnlyCollection<int>? sportIds = null)
        {
            if (sportIds is not null && sportIds.Count == 0) return new List<MatchResult>();

            // a result only exists for a game whose two houses are known, so these are plain joins
            var sql = @"
                SELECT r.ResultId, r.MatchId, r.HomeScore, r.AwayScore, r.WinnerHouseId, r.Status,
                       r.SubmittedById, r.SubmittedAt, r.ConfirmedAt, r.Notes, r.Feedback,
                       sp.Name AS SportName, hh.Name AS HomeHouseName, ah.Name AS AwayHouseName,
                       m.MatchDate, m.HomeHouseId, m.AwayHouseId, m.SportId
                FROM dbo.MatchResults r
                JOIN dbo.MatchSchedules m ON m.MatchId = r.MatchId
                JOIN dbo.Sports sp ON sp.SportId = m.SportId
                JOIN dbo.Houses hh ON hh.HouseId = m.HomeHouseId
                JOIN dbo.Houses ah ON ah.HouseId = m.AwayHouseId"
                + (sportIds is null ? "" : " WHERE m.SportId IN @sportIds")
                + @" ORDER BY CASE r.Status WHEN 'Pending' THEN 0 WHEN 'Returned' THEN 1 ELSE 2 END, r.SubmittedAt DESC";

            await using var db = _db.Create();
            return (await db.QueryAsync<MatchResult>(sql, new { sportIds })).ToList();
        }

        public async Task<string?> SubmitAsync(int matchId, int homeScore, int awayScore, int? coordinatorId, string? notes = null)
        {
            if (homeScore < 0 || awayScore < 0) return "Scores cannot be negative.";

            try
            {
                await using var db = _db.Create();

                var teams = await GetTeamsAsync(db, matchId);
                if (teams is null) return "That match was not found.";
                if (teams.HomeHouseId is null || teams.AwayHouseId is null)
                    return "Both teams must be decided before a result can be sent.";

                var winner = WinnerOf(teams, homeScore, awayScore);
                var note = Clip(notes?.Trim(), 500);

                var existing = await db.QuerySingleOrDefaultAsync<ExistingResult>(
                    "SELECT ResultId, Status FROM dbo.MatchResults WHERE MatchId = @matchId", new { matchId });

                if (existing is null)
                {
                    await db.ExecuteAsync(@"
                        INSERT dbo.MatchResults (MatchId, HomeScore, AwayScore, WinnerHouseId, Status, SubmittedById, Notes)
                        VALUES (@matchId, @homeScore, @awayScore, @winner, 'Pending', @coordinatorId, @note)",
                        new { matchId, homeScore, awayScore, winner, coordinatorId, note });
                }
                else if (existing.Status == "Confirmed")
                {
                    return "This result is already official. Ask the Admin if it needs to be changed.";
                }
                else
                {
                    // Pending or Returned: send it again for review
                    await db.ExecuteAsync(@"
                        UPDATE dbo.MatchResults
                        SET HomeScore = @homeScore, AwayScore = @awayScore, WinnerHouseId = @winner,
                            Status = 'Pending', SubmittedById = @coordinatorId, SubmittedAt = SYSDATETIME(),
                            ConfirmedAt = NULL, Notes = @note, Feedback = NULL
                        WHERE ResultId = @ResultId",
                        new { homeScore, awayScore, winner, coordinatorId, note, existing.ResultId });
                }
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex); }
        }

        public async Task<string?> SaveAsConfirmedAsync(int matchId, int homeScore, int awayScore)
        {
            if (homeScore < 0 || awayScore < 0) return "Scores cannot be negative.";

            try
            {
                await using var db = _db.Create();

                var teams = await GetTeamsAsync(db, matchId);
                if (teams is null) return "That match was not found.";
                if (teams.HomeHouseId is null || teams.AwayHouseId is null)
                    return "Both teams must be decided before a result can be recorded.";

                var winner = WinnerOf(teams, homeScore, awayScore);

                await db.OpenAsync();
                await using var tx = await db.BeginTransactionAsync();

                var existingId = await db.ExecuteScalarAsync<int?>(
                    "SELECT ResultId FROM dbo.MatchResults WHERE MatchId = @matchId", new { matchId }, tx);

                if (existingId is null)
                {
                    await db.ExecuteAsync(@"
                        INSERT dbo.MatchResults (MatchId, HomeScore, AwayScore, WinnerHouseId, Status, ConfirmedAt)
                        VALUES (@matchId, @homeScore, @awayScore, @winner, 'Confirmed', SYSDATETIME())",
                        new { matchId, homeScore, awayScore, winner }, tx);
                }
                else
                {
                    await db.ExecuteAsync(@"
                        UPDATE dbo.MatchResults
                        SET HomeScore = @homeScore, AwayScore = @awayScore, WinnerHouseId = @winner,
                            Status = 'Confirmed', ConfirmedAt = SYSDATETIME(), Feedback = NULL
                        WHERE ResultId = @id",
                        new { homeScore, awayScore, winner, id = existingId.Value }, tx);
                }

                await MarkCompletedAsync(db, matchId, tx);
                await tx.CommitAsync();
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex); }
        }

        public async Task ConfirmAsync(int resultId)
        {
            await using var db = _db.Create();
            await db.OpenAsync();
            await using var tx = await db.BeginTransactionAsync();

            var matchId = await db.ExecuteScalarAsync<int?>(
                "SELECT MatchId FROM dbo.MatchResults WHERE ResultId = @resultId", new { resultId }, tx);
            if (matchId is null) return;

            await db.ExecuteAsync(
                "UPDATE dbo.MatchResults SET Status = 'Confirmed', ConfirmedAt = SYSDATETIME(), Feedback = NULL WHERE ResultId = @resultId",
                new { resultId }, tx);
            await MarkCompletedAsync(db, matchId.Value, tx);
            await tx.CommitAsync();
        }

        public async Task ReturnForRevisionAsync(int resultId, string? feedback)
        {
            await using var db = _db.Create();
            await db.ExecuteAsync(
                "UPDATE dbo.MatchResults SET Status = 'Returned', ConfirmedAt = NULL, Feedback = @feedback WHERE ResultId = @resultId",
                new { resultId, feedback = Clip(feedback?.Trim(), 500) });
        }

        public async Task DeleteAsync(int resultId)
        {
            await using var db = _db.Create();
            await db.ExecuteAsync("DELETE FROM dbo.MatchResults WHERE ResultId = @resultId", new { resultId });
        }

        // ----- helpers -----
        private static Task<MatchTeams?> GetTeamsAsync(SqlConnection db, int matchId) =>
            db.QuerySingleOrDefaultAsync<MatchTeams>(
                "SELECT HomeHouseId, AwayHouseId FROM dbo.MatchSchedules WHERE MatchId = @matchId", new { matchId });

        // the winning house, or null for a draw
        private static int? WinnerOf(MatchTeams t, int homeScore, int awayScore) =>
            homeScore == awayScore ? null : (homeScore > awayScore ? t.HomeHouseId : t.AwayHouseId);

        private static Task MarkCompletedAsync(SqlConnection db, int matchId, System.Data.Common.DbTransaction tx) =>
            db.ExecuteAsync(
                "UPDATE dbo.MatchSchedules SET Status = 'Completed' WHERE MatchId = @matchId AND Status <> 'Cancelled'",
                new { matchId }, tx);

        private static string? Clip(string? text, int max) =>
            string.IsNullOrEmpty(text) ? null : (text.Length > max ? text[..max] : text);
    }
}