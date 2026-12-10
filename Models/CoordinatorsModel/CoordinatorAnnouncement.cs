public class CoordinatorAnnouncement
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Sport { get; set; } = "";
    public string Coordinator { get; set; } = "";
    public string House { get; set; } = "";            // the coordinator's house. Only students of this house see it.
    public string Audience { get; set; } = "All students";
    public string Status { get; set; } = AnnouncementStatus.Pending;
    public string? Feedback { get; set; }              // the admin's note when changes are requested
    public DateTime Date { get; set; } = DateTime.Now; // the day it was submitted

    // Calendar details (only when the announcement is a match or event)
    public DateTime? EventDate { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string? Venue { get; set; }
    public string? Category { get; set; }
    public string? EventType { get; set; }             // Court | Esports | Individual | Special
    public string? Home { get; set; }
    public string? Away { get; set; }

    public bool HasEvent => EventDate.HasValue;
}
