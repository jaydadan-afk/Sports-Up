namespace SportsUp.Models
{
    public class User
    {
        //Login user accounts
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;        // Admin, SportsCoordinator or Student
        public string Status { get; set; } = "Active";          // Pending (waiting for Admin approval), Active, Inactive or Declined
        public DateTime CreatedAt { get; set; }

    }

    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Coordinator = "SportsCoordinator";
        public const string Student = "Student";
    }
}
