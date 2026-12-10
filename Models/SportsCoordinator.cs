namespace SportsUp.Models
{
    public class SportsCoordinator
    {
        public int CoordinatorId { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int HouseId { get; set; }
        public string Status { get; set; } = "Active";

        // filled by joins, not stored in this table
        public string Username { get; set; } = string.Empty;
        public string HouseName { get; set; } = string.Empty;
        public List<int> SportIds { get; set; } = new();
        public List<string> SportNames { get; set; } = new();
    }
}
