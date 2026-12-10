namespace SportsUp.Models
{
    public class MatchSchedule
    {
        public int MatchId { get; set; }
        public int SportId { get; set; }

        // null while a team is not decided yet (the label, such as "TOP 1", is shown instead)
        public int? HomeHouseId { get; set; }
        public int? AwayHouseId { get; set; }
        public string? HomeLabel { get; set; }
        public string? AwayLabel { get; set; }

        public int? GameNo { get; set; }                        // Game 1, Game 2 ... within a sport

        public DateTime MatchDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public string? Venue { get; set; }
        public string? Category { get; set; }                   // Men, Women, Mixed or Open
        public string Status { get; set; } = "Scheduled";       // Scheduled, Ongoing, Completed, Cancelled

        // true once both houses are chosen (a result can only be sent for such a game)
        public bool TeamsSet => HomeHouseId.HasValue && AwayHouseId.HasValue;

        // filled by joins (the label is used when the team is not decided yet)
        public string SportName { get; set; } = string.Empty;
        public string HomeHouseName { get; set; } = string.Empty;
        public string AwayHouseName { get; set; } = string.Empty;
    }
}