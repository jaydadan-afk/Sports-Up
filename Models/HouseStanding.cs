namespace SportsUp.Models
{
    // One row of the overall house ranking. Worked out from the Admin-confirmed match results only.
    public class HouseStanding
    {
        public int HouseId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public int Rank { get; set; }
        public int Points { get; set; }                         // total placement points across all sports
        public int P1 { get; set; }                             // number of 1st-place finishes
        public int P2 { get; set; }
        public int P3 { get; set; }
        public int P4 { get; set; }
        public int P5 { get; set; }
        public int Events { get; set; }                         // sports this house has played in
        public int Played { get; set; }                         // matches
        public int Won { get; set; }
        public int Drawn { get; set; }
        public int Lost { get; set; }
    }

    // A house's place inside one sport, worked out from its confirmed matches in that sport.
    public class SportStanding
    {
        public int SportId { get; set; }
        public string SportName { get; set; } = string.Empty;
        public int HouseId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public int Place { get; set; }
        public int Played { get; set; }
        public int Won { get; set; }
        public int Drawn { get; set; }
        public int Lost { get; set; }
        public int ScoreFor { get; set; }
        public int ScoreAgainst { get; set; }
        public int MatchPoints { get; set; }
        public int Points { get; set; }                         // placement points (1st = 25 ...)
    }
}
