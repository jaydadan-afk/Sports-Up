namespace SportsUp.Models
{
    public class SportCategory
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = "Active";
        public int SportCount { get; set; }                         // filled by a count
    }
}
