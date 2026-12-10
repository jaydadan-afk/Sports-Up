namespace SportsUp.Models
{
    public class Sport
    {
        public int SportId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string? Format { get; set; }                     // example: 5 vs 5
        public string? Platform { get; set; }                   // esports only: Mobile or PC
        public string Status { get; set; } = "Active";
        public string CategoryName { get; set; } = string.Empty;   // filled by a join
    }
}
