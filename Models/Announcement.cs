namespace SportsUp.Models
{
    public class Announcement
    {

        public int AnnouncementId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime PostedAt { get; set; }
    }
}
