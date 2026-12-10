using SportsUp.DTOs;

namespace SportsUp.Services.Interfaces
{
	/// <summary>Everything the student pages and the /api/student endpoints need.</summary>
	public interface IStudentPortalService
	{
		Task<StudentDashboardDTO> GetDashboardAsync(int studentId);
		Task<StudentProfileDTO?> GetProfileAsync(int studentId);
		Task<ServiceResult> UpdateProfileAsync(int studentId, UpdateProfileDTO dto);
		Task<ServiceResult> ChangePasswordAsync(int studentId, ChangePasswordDTO dto);

		Task<List<RegistrationItemDTO>> GetRegistrationsAsync(int studentId);
		Task<RegistrationOptionsDTO> GetRegistrationOptionsAsync();
		Task<ServiceResult> RegisterAsync(int studentId, CreateRegistrationDTO dto);
		Task<ServiceResult> CancelRegistrationAsync(int studentId, int registrationId);

		Task<List<StudentTeamDTO>> GetTeamsAsync(int studentId);
		Task<List<HouseOptionDTO>> GetHousesAsync();
		Task<List<MatchScheduleItemDTO>> GetSchedulesAsync(int? sportId = null, int? houseId = null);
		Task<List<MatchResultItemDTO>> GetResultsAsync();
		Task<List<HouseStandingDTO>> GetStandingsAsync();
		Task<List<AnnouncementItemDTO>> GetAnnouncementsAsync(int top = 20);
	}
}