namespace SportsUp.Models
{
    // What the coordinator portal needs to know about the signed-in coordinator.
    public class CoordinatorProfile
    {
        public int CoordinatorId { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int HouseId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public List<Sport> Sports { get; set; } = new();
    }
}
