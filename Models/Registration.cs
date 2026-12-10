namespace SportsUp.Models
{
    public class Registration
    {
        public int RegistrationId { get; set; }
        public int StudentId { get; set; }
        public int SportId { get; set; }
        public string Category { get; set; } = "Open";          // Boys, Girls, Mixed or Open
        public string Status { get; set; } = "Pending";         // Pending, Approved or Declined
        public DateTime RegisteredAt { get; set; }
        public DateTime? ReviewedAt { get; set; }

        // filled by joins
        public string StudentNumber { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string HouseName { get; set; } = string.Empty;
        public string SportName { get; set; } = string.Empty;
    }
}
