using System.ComponentModel.DataAnnotations;

namespace SportsUp.DTOs
{
	public class ServiceResult
	{
		public bool Success { get; set; }
		public string Message { get; set; } = string.Empty;
		public static ServiceResult Ok(string message) => new() { Success = true, Message = message };
		public static ServiceResult Fail(string message) => new() { Success = false, Message = message };
	}

	public class StudentProfileDTO
	{
		public int Id { get; set; }
		public string StudentId { get; set; } = string.Empty;
		public string FirstName { get; set; } = string.Empty;
		public string MiddleName { get; set; } = string.Empty;
		public string LastName { get; set; } = string.Empty;
		public string FullName { get; set; } = string.Empty;     // set by Mapster config
		public string? Email { get; set; }
		public string? Username { get; set; }
		public string? Gender { get; set; }
		public string Course { get; set; } = string.Empty;       // "Program"
		public string Department { get; set; } = string.Empty;
		public int YearLevel { get; set; }
		public int HouseId { get; set; }
		public string House { get; set; } = string.Empty;
		public string HouseColor { get; set; } = "#6D4FE0";

		public string YearLevelText => YearLevel switch
		{
			1 => "1st year",
			2 => "2nd year",
			3 => "3rd year",
			_ => $"{YearLevel}th year"
		};
	}

	public class UpdateProfileDTO
	{
		[Required, StringLength(30, MinimumLength = 3)]
		public string Username { get; set; } = string.Empty;

		[Required, EmailAddress]
		public string Email { get; set; } = string.Empty;

		/// <summary>"Male", "Female" or empty (not set).</summary>
		public string? Gender { get; set; }

		[Range(1, 4)]
		public int YearLevel { get; set; } = 1;
	}

	public class ChangePasswordDTO
	{
		[Required] public string CurrentPassword { get; set; } = string.Empty;
		[Required, MinLength(8)] public string NewPassword { get; set; } = string.Empty;
		[Required] public string ConfirmPassword { get; set; } = string.Empty;
	}

	public class SportOptionDTO
	{
		public int Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Type { get; set; } = "Team";       // Team / Individual
		public bool IsEsport { get; set; }
	}

	public class CategoryOptionDTO
	{
		public int Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
	}

	public class RegistrationOptionsDTO
	{
		public List<SportOptionDTO> Sports { get; set; } = new();
		public List<CategoryOptionDTO> Categories { get; set; } = new();
	}

	public class HouseOptionDTO
	{
		public int Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Color { get; set; } = "#6D4FE0";
	}

	public class CreateRegistrationDTO
	{
		[Range(1, int.MaxValue)] public int SportId { get; set; }
		[Range(1, int.MaxValue)] public int CategoryId { get; set; }
	}

	public class RegistrationItemDTO
	{
		public int Id { get; set; }
		public int SportId { get; set; }
		public string Sport { get; set; } = string.Empty;
		public string SportType { get; set; } = string.Empty;
		public bool IsEsport { get; set; }
		public int CategoryId { get; set; }
		public string Category { get; set; } = string.Empty;
		public string House { get; set; } = string.Empty;
		public string HouseColor { get; set; } = "#6D4FE0";
		public string Status { get; set; } = "Pending";
		public string? Remarks { get; set; }
		public DateTime CreatedAt { get; set; }
	}

	public class TeamMemberItemDTO
	{
		public string Name { get; set; } = string.Empty;
		public string Role { get; set; } = "Member";
	}

	public class StudentTeamDTO
	{
		public int TeamId { get; set; }
		public string TeamName { get; set; } = string.Empty;
		public string House { get; set; } = string.Empty;
		public string HouseColor { get; set; } = "#6D4FE0";
		public string Sport { get; set; } = string.Empty;
		public string Category { get; set; } = string.Empty;
		public string? CaptainName { get; set; }
		public int MemberCount { get; set; }
		public List<TeamMemberItemDTO> Members { get; set; } = new();
		public string SportLabel => $"{Sport} ({Category})";
	}

	public class MatchScheduleItemDTO
	{
		public int Id { get; set; }
		public string Sport { get; set; } = string.Empty;
		public string Category { get; set; } = string.Empty;
		public int HomeHouseId { get; set; }
		public string HomeHouse { get; set; } = string.Empty;
		public string HomeColor { get; set; } = "#6D4FE0";
		public int AwayHouseId { get; set; }
		public string AwayHouse { get; set; } = string.Empty;
		public string AwayColor { get; set; } = "#6D4FE0";
		public DateTime ScheduledAt { get; set; }
		public string Venue { get; set; } = string.Empty;
		public string? Round { get; set; }
		public string Status { get; set; } = "Upcoming";
		public string Matchup => $"{HomeHouse} vs {AwayHouse}";
		public string SportLabel => $"{Sport} ({Category})";
	}

	public class MatchResultItemDTO
	{
		public int Id { get; set; }
		public string Sport { get; set; } = string.Empty;
		public string Category { get; set; } = string.Empty;
		public string HomeHouse { get; set; } = string.Empty;
		public string HomeColor { get; set; } = "#6D4FE0";
		public string AwayHouse { get; set; } = string.Empty;
		public string AwayColor { get; set; } = "#6D4FE0";
		public int HomeScore { get; set; }
		public int AwayScore { get; set; }
		public DateTime PlayedAt { get; set; }
		public string Status { get; set; } = "Completed";
		public string SportLabel => $"{Sport} ({Category})";
	}

	public class HouseStandingDTO
	{
		public int HouseId { get; set; }
		public string House { get; set; } = string.Empty;
		public string Color { get; set; } = "#6D4FE0";
		public int Gold { get; set; }
		public int Silver { get; set; }
		public int Bronze { get; set; }
		public int Points { get; set; }
	}

	public class AnnouncementItemDTO
	{
		public int Id { get; set; }
		public string Title { get; set; } = string.Empty;
		public string Content { get; set; } = string.Empty;
		public DateTime PublishedAt { get; set; }
	}
}