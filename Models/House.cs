namespace SportsUp.Models
{
    public class House
    {
        public int HouseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Color { get; set; }
        public string? LogoUrl { get; set; }                    // picture saved under /uploads
        public string Status { get; set; } = "Active";          // Active or Inactive
    }
}
