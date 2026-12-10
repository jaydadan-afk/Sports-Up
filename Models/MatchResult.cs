namespace SportsUp.Models
{
    public class MatchResult
    {
        public int ResultId { get; set; }
        public int MatchId { get; set; }
        public int HomeScore { get; set; }
        public int AwayScore { get; set; }
        public int? WinnerHouseId { get; set; }
        public string Status { get; set; } = "Pending";         // Pending, Confirmed or Returned (sent back for revision)
        public int? SubmittedById { get; set; }                 // coordinator who submitted it
        public DateTime SubmittedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public string? Notes { get; set; }                      // the coordinator's remarks
        public string? Feedback { get; set; }                   // the Admin's note when a result is returned

        // filled by joins
        public string SportName { get; set; } = string.Empty;
        public string HomeHouseName { get; set; } = string.Empty;
        public string AwayHouseName { get; set; } = string.Empty;
        public DateTime MatchDate { get; set; }
        public int HomeHouseId { get; set; }
        public int AwayHouseId { get; set; }
        public int SportId { get; set; }
        public int? GameNo { get; set; }                       // game number on the printed schedule
        public string? Category { get; set; }                  // Men, Women ...
    }
}