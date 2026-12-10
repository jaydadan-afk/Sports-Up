namespace SportsUp.Models
{
	public class Student
	{
		//Student information
		public int Id { get; set; }
		public int? UserId { get; set; }                 // login account (null = no login yet)
		public string StudentId { get; set; } = string.Empty;
		public string FirstName { get; set; } = string.Empty;
		public string MiddleName { get; set; } = string.Empty;
		public string LastName { get; set; } = string.Empty;
		public string Course { get; set; } = string.Empty;      // shown as "Program"
		public string Department { get; set; } = string.Empty;
		public int YearLevel { get; set; }
		public int HouseId { get; set; }
		public string House { get; set; } = string.Empty;       // house NAME (filled by a join)

		// Filled by joins when reading (not columns of the Students table):
		public string HouseColor { get; set; } = "#6D4FE0";
		public string? Email { get; set; }
		public string? Username { get; set; }
		public string? Gender { get; set; }                     // Male / Female (Students.Gender column)
	}
}