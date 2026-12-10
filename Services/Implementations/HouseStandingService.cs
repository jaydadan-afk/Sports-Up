using Dapper;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class HouseStandingService : IHouseStandingService
    {
        private readonly DatabaseConnection _db;
        private readonly ISettingsService _settings;

        public HouseStandingService(DatabaseConnection db, ISettingsService settings)
        {
            _db = db;
            _settings = settings;
        }

        private class ConfirmedRow
        {
            public int SportId { get; set; }
            public string SportName { get; set; } = "";
            public int HouseId { get; set; }
            public int ScoreFor { get; set; }
            public int ScoreAgainst { get; set; }
        }

        public async Task<int[]> GetPlacePointsAsync()
        {
            var defaults = new[] { 25, 20, 15, 10, 5 };
            var keys = new[] { "Points.1st", "Points.2nd", "Points.3rd", "Points.4th", "Points.5th" };
            var result = new int[5];
            for (var i = 0; i < 5; i++)
                result[i] = int.TryParse(await _settings.GetAsync(keys[i], defaults[i].ToString()), out var v) ? v : defaults[i];
            return result;
        }

        public async Task<DateTime?> GetLastUpdatedAsync()
        {
            await using var db = _db.Create();
            return await db.ExecuteScalarAsync<DateTime?>("SELECT MAX(ConfirmedAt) FROM dbo.MatchResults WHERE Status = 'Confirmed'");
        }

        // Every confirmed match gives one row for the home house and one for the away house.
        private async Task<(List<ConfirmedRow> Rows, List<House> Houses)> LoadAsync()
        {
            await using var db = _db.Create();
            var rows = (await db.QueryAsync<ConfirmedRow>(@"
                SELECT m.SportId, sp.Name AS SportName, m.HomeHouseId AS HouseId, r.HomeScore AS ScoreFor, r.AwayScore AS ScoreAgainst
                FROM dbo.MatchResults r
                JOIN dbo.MatchSchedules m ON m.MatchId = r.MatchId
                JOIN dbo.Sports sp ON sp.SportId = m.SportId
                WHERE r.Status = 'Confirmed' AND m.HomeHouseId IS NOT NULL AND m.AwayHouseId IS NOT NULL
                UNION ALL
                SELECT m.SportId, sp.Name, m.AwayHouseId, r.AwayScore, r.HomeScore
                FROM dbo.MatchResults r
                JOIN dbo.MatchSchedules m ON m.MatchId = r.MatchId
                JOIN dbo.Sports sp ON sp.SportId = m.SportId
                WHERE r.Status = 'Confirmed' AND m.HomeHouseId IS NOT NULL AND m.AwayHouseId IS NOT NULL")).ToList();
            var houses = (await db.QueryAsync<House>("SELECT HouseId, Name, Color, LogoUrl, Status FROM dbo.Houses WHERE Status = 'Active'")).ToList();
            return (rows, houses);
        }

        public async Task<List<SportStanding>> GetSportStandingsAsync()
        {
            var win = await Rule("Points.Win", 3);
            var draw = await Rule("Points.Draw", 1);
            var loss = await Rule("Points.Loss", 0);
            var placePoints = await GetPlacePointsAsync();
            var (rows, houses) = await LoadAsync();
            var names = houses.ToDictionary(h => h.HouseId, h => h.Name);

            var result = new List<SportStanding>();
            foreach (var sport in rows.GroupBy(r => r.SportId))
            {
                var table = sport
                    .Where(r => names.ContainsKey(r.HouseId))
                    .GroupBy(r => r.HouseId)
                    .Select(g => new SportStanding
                    {
                        SportId = sport.Key,
                        SportName = g.First().SportName,
                        HouseId = g.Key,
                        HouseName = names[g.Key],
                        Played = g.Count(),
                        Won = g.Count(x => x.ScoreFor > x.ScoreAgainst),
                        Drawn = g.Count(x => x.ScoreFor == x.ScoreAgainst),
                        Lost = g.Count(x => x.ScoreFor < x.ScoreAgainst),
                        ScoreFor = g.Sum(x => x.ScoreFor),
                        ScoreAgainst = g.Sum(x => x.ScoreAgainst)
                    })
                    .ToList();

                foreach (var s in table) s.MatchPoints = s.Won * win + s.Drawn * draw + s.Lost * loss;

                // order inside a sport: match points, then wins, then score difference, then name
                var ordered = table
                    .OrderByDescending(s => s.MatchPoints)
                    .ThenByDescending(s => s.Won)
                    .ThenByDescending(s => s.ScoreFor - s.ScoreAgainst)
                    .ThenBy(s => s.HouseName)
                    .ToList();

                for (var i = 0; i < ordered.Count; i++)
                {
                    ordered[i].Place = i + 1;
                    ordered[i].Points = i < placePoints.Length ? placePoints[i] : 0;
                }
                result.AddRange(ordered);
            }
            return result.OrderBy(s => s.SportName).ThenBy(s => s.Place).ToList();
        }

        public async Task<List<HouseStanding>> GetOverallAsync()
        {
            var (_, houses) = await LoadAsync();
            var sportTables = await GetSportStandingsAsync();

            var list = houses.Select(h =>
            {
                var mine = sportTables.Where(s => s.HouseId == h.HouseId).ToList();
                return new HouseStanding
                {
                    HouseId = h.HouseId,
                    HouseName = h.Name,
                    Events = mine.Count,
                    Points = mine.Sum(s => s.Points),
                    P1 = mine.Count(s => s.Place == 1),
                    P2 = mine.Count(s => s.Place == 2),
                    P3 = mine.Count(s => s.Place == 3),
                    P4 = mine.Count(s => s.Place == 4),
                    P5 = mine.Count(s => s.Place == 5),
                    Played = mine.Sum(s => s.Played),
                    Won = mine.Sum(s => s.Won),
                    Drawn = mine.Sum(s => s.Drawn),
                    Lost = mine.Sum(s => s.Lost)
                };
            }).ToList();

            // tie rule used on the standings page: points, then 1st places, then 2nd places
            var ranked = list
                .OrderByDescending(h => h.Points)
                .ThenByDescending(h => h.P1)
                .ThenByDescending(h => h.P2)
                .ThenBy(h => h.HouseName)
                .ToList();

            for (var i = 0; i < ranked.Count; i++) ranked[i].Rank = i + 1;
            return ranked;
        }

        private async Task<int> Rule(string key, int fallback)
            => int.TryParse(await _settings.GetAsync(key, fallback.ToString()), out var v) ? v : fallback;

        public async Task<List<SportPlacement>> GetPlacementsAsync(int sportId)
        {
            await using var db = _db.Create();
            return (await db.QueryAsync<SportPlacement>(
                "SELECT SportId, HouseId, Place FROM dbo.SportPlacements WHERE SportId = @sportId ORDER BY Place",
                new { sportId })).ToList();
        }

        public async Task SavePlacementsAsync(int sportId, IEnumerable<SportPlacement> placements)
        {
            await using var db = _db.Create();
            await db.OpenAsync();
            await using var tx = await db.BeginTransactionAsync();
            await db.ExecuteAsync("DELETE FROM dbo.SportPlacements WHERE SportId = @sportId", new { sportId }, tx);
            foreach (var p in placements)
                await db.ExecuteAsync(
                    "INSERT dbo.SportPlacements (SportId, HouseId, Place) VALUES (@sportId, @HouseId, @Place)",
                    new { sportId, p.HouseId, p.Place }, tx);
            await tx.CommitAsync();
        }
    }
}