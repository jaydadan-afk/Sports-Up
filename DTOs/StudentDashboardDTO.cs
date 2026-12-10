namespace SportsUp.DTOs
{
    public class StudentDashboardDTO
    {
        public string FirstName { get; set; } = string.Empty;
        public int RegistrationCount { get; set; }
        public int TeamCount { get; set; }
        public int UpcomingMatchCount { get; set; }
        public StudentTeamDTO? PrimaryTeam { get; set; }
        public MatchScheduleItemDTO? NextMatch { get; set; }
        public string? NextMatchOpponent { get; set; }
        public List<MatchScheduleItemDTO> UpcomingMatches { get; set; } = new();
        public List<AnnouncementItemDTO> LatestAnnouncements { get; set; } = new();
    }
}
