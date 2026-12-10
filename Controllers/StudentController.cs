using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsUp.DTOs;
using SportsUp.Services.Interfaces;

namespace SportsUp.Controllers
{
	/// <summary>Student portal API. The student is always taken from the JWT, never from the URL.</summary>
	[Route("api/[controller]")]
	[ApiController]
	[Authorize(Roles = "Student")]
	public class StudentController(IStudentPortalService portal) : ControllerBase
	{
		private int StudentId => int.TryParse(User.FindFirst("studentId")?.Value, out var id) ? id : 0;

		[HttpGet("dashboard")]
		public async Task<ActionResult<StudentDashboardDTO>> Dashboard() => Ok(await portal.GetDashboardAsync(StudentId));

		[HttpGet("profile")]
		public async Task<ActionResult<StudentProfileDTO>> Profile()
		{
			var profile = await portal.GetProfileAsync(StudentId);
			return profile is null ? NotFound() : Ok(profile);
		}

		[HttpPut("profile")]
		public async Task<IActionResult> UpdateProfile(UpdateProfileDTO dto)
		{
			var result = await portal.UpdateProfileAsync(StudentId, dto);
			return result.Success ? Ok(result) : BadRequest(result);
		}

		[HttpPut("profile/password")]
		public async Task<IActionResult> ChangePassword(ChangePasswordDTO dto)
		{
			var result = await portal.ChangePasswordAsync(StudentId, dto);
			return result.Success ? Ok(result) : BadRequest(result);
		}

		[HttpGet("registrations")]
		public async Task<ActionResult<List<RegistrationItemDTO>>> Registrations() => Ok(await portal.GetRegistrationsAsync(StudentId));

		[HttpGet("registration-options")]
		public async Task<ActionResult<RegistrationOptionsDTO>> RegistrationOptions() => Ok(await portal.GetRegistrationOptionsAsync());

		[HttpPost("registrations")]
		public async Task<IActionResult> Register(CreateRegistrationDTO dto)
		{
			var result = await portal.RegisterAsync(StudentId, dto);
			return result.Success ? Ok(result) : BadRequest(result);
		}

		[HttpDelete("registrations/{id:int}")]
		public async Task<IActionResult> CancelRegistration(int id)
		{
			var result = await portal.CancelRegistrationAsync(StudentId, id);
			return result.Success ? Ok(result) : BadRequest(result);
		}

		[HttpGet("teams")]
		public async Task<ActionResult<List<StudentTeamDTO>>> Teams() => Ok(await portal.GetTeamsAsync(StudentId));

		[HttpGet("schedules")]
		public async Task<ActionResult<List<MatchScheduleItemDTO>>> Schedules([FromQuery] int? sportId, [FromQuery] int? houseId)
			=> Ok(await portal.GetSchedulesAsync(sportId, houseId));

		[HttpGet("results")]
		public async Task<ActionResult<List<MatchResultItemDTO>>> Results() => Ok(await portal.GetResultsAsync());

		[HttpGet("standings")]
		public async Task<ActionResult<List<HouseStandingDTO>>> Standings() => Ok(await portal.GetStandingsAsync());

		[HttpGet("announcements")]
		public async Task<ActionResult<List<AnnouncementItemDTO>>> Announcements() => Ok(await portal.GetAnnouncementsAsync());
	}
}