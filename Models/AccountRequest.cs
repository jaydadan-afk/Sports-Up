namespace SportsUp.Models
{
    // One student sign-in account as the Admin sees it on the Registrations page.
    public class AccountRequest
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";         // Pending, Active (approved), Declined or Inactive
        public DateTime CreatedAt { get; set; }
    }
}
