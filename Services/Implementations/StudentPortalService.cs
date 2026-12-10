using System.Net.Mail;
using System.Text.RegularExpressions;
using Dapper;
using MapsterMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.DTOs;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
	public class StudentPortalService(DatabaseConnection db, IMapper mapper, IPasswordHasher<User> hasher) : IStudentPortalService
	{
		private static readonly Regex UsernamePattern = new(@"^[A-Za-z0-9._-]{3,30}$", RegexOptions.Compiled);
		private static readonly string[] Genders = { "Male", "Female" };

		// ---------------------------------------------------------------- SQL
		private const string ProfileSql = @"
            SELECT s.Id, s.UserId, s.StudentId, s.FirstName, s.MiddleName, s.LastName, s.Course, s.Department,
                   s.YearLevel, s.Gender, s.HouseId, h.Name AS House, h.Color AS HouseColor, u.Email, u.Username
            FROM Students s
            JOIN Houses h ON h.Id = s.HouseId
            LEFT JOIN Users u ON u.Id = s.UserId
            WHERE s.Id = @StudentId";

		private const string TeamSql = @"
            SELECT t.Id AS TeamId, t.Name AS TeamName, h.Name AS House, h.Color AS HouseColor,
                   sp.Name AS Sport, sc.Name AS Category,
                   (SELECT TOP 1 CONCAT(c.FirstName, ' ', c.LastName)
                      FROM TeamMembers cm JOIN Students c ON c.Id = cm.StudentId
                      WHERE cm.TeamId = t.Id AND cm.Role = 'Captain') AS CaptainName,
                   (SELECT COUNT(*) FROM TeamMembers x WHERE x.TeamId = t.Id) AS MemberCount
            FROM TeamMembers tm
            JOIN Teams t ON t.Id = tm.TeamId
            JOIN Houses h ON h.Id = t.HouseId
            JOIN Sports sp ON sp.Id = t.SportId
            JOIN SportCategories sc ON sc.Id = t.SportCategoryId
            WHERE tm.StudentId = @StudentId
            ORDER BY sp.Name";

		private const string ScheduleSql = @"
            SELECT m.Id, sp.Name AS Sport, sc.Name AS Category,
                   m.HomeHouseId, hh.Name AS HomeHouse, hh.Color AS HomeColor,
                   m.AwayHouseId, ah.Name AS AwayHouse, ah.Color AS AwayColor,
                   m.ScheduledAt, m.Venue, m.Round, m.Status
            FROM MatchSchedules m
            JOIN Sports sp ON sp.Id = m.SportId
            JOIN SportCategories sc ON sc.Id = m.SportCategoryId
            JOIN Houses hh ON hh.Id = m.HomeHouseId
            JOIN Houses ah ON ah.Id = m.AwayHouseId
            WHERE m.Status = 'Upcoming'
              AND (@SportId IS NULL OR m.SportId = @SportId)
              AND (@HouseId IS NULL OR m.HomeHouseId = @HouseId OR m.AwayHouseId = @HouseId)
            ORDER BY m.ScheduledAt";

		private const string AnnouncementSql = @"
            SELECT TOP (@Top) Id, Title, Content, PublishedAt
            FROM Announcements
            WHERE Status = 'Published'
            ORDER BY PublishedAt DESC";

		// ---------------------------------------------------------- Dashboard
		public async Task<StudentDashboardDTO> GetDashboardAsync(int studentId)
		{
			await using var conn = db.Create();

			var student = await conn.QuerySingleOrDefaultAsync<Student>(ProfileSql, new { StudentId = studentId })
						  ?? throw new InvalidOperationException("Student record not found.");

			var registrationCount = await conn.ExecuteScalarAsync<int>(
				"SELECT COUNT(*) FROM Registrations WHERE StudentId = @StudentId", new { StudentId = studentId });

			var teams = (await conn.QueryAsync<StudentTeamDTO>(TeamSql, new { StudentId = studentId })).ToList();

			var houseMatches = (await conn.QueryAsync<MatchScheduleItemDTO>(
				ScheduleSql, new { SportId = (int?)null, HouseId = (int?)student.HouseId })).ToList();

			var next = houseMatches.FirstOrDefault();
			var announcements = (await conn.QueryAsync<AnnouncementItemDTO>(AnnouncementSql, new { Top = 3 })).ToList();

			return new StudentDashboardDTO
			{
				FirstName = student.FirstName,
				RegistrationCount = registrationCount,
				TeamCount = teams.Count,
				UpcomingMatchCount = houseMatches.Count,
				PrimaryTeam = teams.FirstOrDefault(),
				NextMatch = next,
				UpcomingMatches = houseMatches.Take(3).ToList(),
				NextMatchOpponent = next is null ? null : (next.HomeHouseId == student.HouseId ? next.AwayHouse : next.HomeHouse),
				LatestAnnouncements = announcements
			};
		}

		// ------------------------------------------------------------ Profile
		public async Task<StudentProfileDTO?> GetProfileAsync(int studentId)
		{
			await using var conn = db.Create();
			var student = await conn.QuerySingleOrDefaultAsync<Student>(ProfileSql, new { StudentId = studentId });
			return student is null ? null : mapper.Map<StudentProfileDTO>(student);
		}

		public async Task<ServiceResult> UpdateProfileAsync(int studentId, UpdateProfileDTO dto)
		{
			var username = dto.Username?.Trim() ?? string.Empty;
			if (!UsernamePattern.IsMatch(username))
				return ServiceResult.Fail("Username must be 3-30 characters: letters, numbers, dots, dashes or underscores.");
			if (!MailAddress.TryCreate(dto.Email?.Trim(), out var mail))
				return ServiceResult.Fail("Enter a valid email address.");
			if (dto.YearLevel < 1 || dto.YearLevel > 4)
				return ServiceResult.Fail("Year level must be between 1 and 4.");

			string? gender = string.IsNullOrWhiteSpace(dto.Gender) ? null : Genders.FirstOrDefault(g => g.Equals(dto.Gender.Trim(), StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrWhiteSpace(dto.Gender) && gender is null)
				return ServiceResult.Fail("Select Male or Female for gender.");

			await using var conn = db.Create();
			await conn.OpenAsync();
			await using var tx = await conn.BeginTransactionAsync();
			try
			{
				var userId = await conn.ExecuteScalarAsync<int?>(
					"SELECT UserId FROM Students WHERE Id = @StudentId", new { StudentId = studentId }, tx);
				if (userId is null) return ServiceResult.Fail("This student has no login account to update.");

				var usernameTaken = await conn.ExecuteScalarAsync<int>(
					"SELECT COUNT(*) FROM Users WHERE Username = @Username AND Id <> @UserId", new { Username = username, UserId = userId }, tx);
				if (usernameTaken > 0) return ServiceResult.Fail("That username is already taken.");

				var emailTaken = await conn.ExecuteScalarAsync<int>(
					"SELECT COUNT(*) FROM Users WHERE Email = @Email AND Id <> @UserId", new { Email = mail.Address, UserId = userId }, tx);
				if (emailTaken > 0) return ServiceResult.Fail("That email is already used by another account.");

				await conn.ExecuteAsync("UPDATE Users SET Username = @Username, Email = @Email WHERE Id = @UserId",
					new { Username = username, Email = mail.Address, UserId = userId }, tx);
				await conn.ExecuteAsync("UPDATE Students SET YearLevel = @YearLevel, Gender = @Gender WHERE Id = @StudentId",
					new { dto.YearLevel, Gender = gender, StudentId = studentId }, tx);

				await tx.CommitAsync();
				return ServiceResult.Ok("Profile updated.");
			}
			catch (SqlException ex) when (ex.Number is 2627 or 2601)
			{
				await tx.RollbackAsync();
				return ServiceResult.Fail("That username or email is already used by another account.");
			}
		}

		public async Task<ServiceResult> ChangePasswordAsync(int studentId, ChangePasswordDTO dto)
		{
			if (string.IsNullOrEmpty(dto.CurrentPassword))
				return ServiceResult.Fail("Enter your current password.");
			if (string.IsNullOrEmpty(dto.NewPassword) || dto.NewPassword.Length < 8)
				return ServiceResult.Fail("New password must be at least 8 characters.");
			if (dto.NewPassword != dto.ConfirmPassword)
				return ServiceResult.Fail("New password and confirmation do not match.");
			if (dto.NewPassword == dto.CurrentPassword)
				return ServiceResult.Fail("New password must be different from your current password.");

			await using var conn = db.Create();
			var user = await conn.QuerySingleOrDefaultAsync<User>(@"
                SELECT u.Id, u.Username, u.Email, u.PasswordHash, u.Role
                FROM Students s JOIN Users u ON u.Id = s.UserId
                WHERE s.Id = @StudentId", new { StudentId = studentId });
			if (user is null) return ServiceResult.Fail("This student has no login account to update.");

			if (hasher.VerifyHashedPassword(user, user.PasswordHash, dto.CurrentPassword) == PasswordVerificationResult.Failed)
				return ServiceResult.Fail("Your current password is incorrect.");

			await conn.ExecuteAsync("UPDATE Users SET PasswordHash = @Hash WHERE Id = @Id",
				new { Hash = hasher.HashPassword(user, dto.NewPassword), user.Id });
			return ServiceResult.Ok("Password changed.");
		}

		// ------------------------------------------------------ Registrations
		public async Task<List<RegistrationItemDTO>> GetRegistrationsAsync(int studentId)
		{
			const string sql = @"
                SELECT r.Id, r.SportId, sp.Name AS Sport, sp.Type AS SportType, sp.IsEsport,
                       r.SportCategoryId AS CategoryId, sc.Name AS Category,
                       h.Name AS House, h.Color AS HouseColor, r.Status, r.Remarks, r.CreatedAt
                FROM Registrations r
                JOIN Sports sp ON sp.Id = r.SportId
                JOIN SportCategories sc ON sc.Id = r.SportCategoryId
                JOIN Students s ON s.Id = r.StudentId
                JOIN Houses h ON h.Id = s.HouseId
                WHERE r.StudentId = @StudentId
                ORDER BY r.CreatedAt DESC, r.Id DESC";

			await using var conn = db.Create();
			return (await conn.QueryAsync<RegistrationItemDTO>(sql, new { StudentId = studentId })).ToList();
		}

		public async Task<RegistrationOptionsDTO> GetRegistrationOptionsAsync()
		{
			await using var conn = db.Create();
			var sports = await conn.QueryAsync<SportOptionDTO>(
				"SELECT Id, Name, Type, IsEsport FROM Sports WHERE IsActive = 1 ORDER BY IsEsport, Name");
			var categories = await conn.QueryAsync<CategoryOptionDTO>(
				"SELECT Id, Name, Description FROM SportCategories WHERE IsActive = 1 ORDER BY Id");
			return new RegistrationOptionsDTO { Sports = sports.ToList(), Categories = categories.ToList() };
		}

		/// <summary>Categories a student of the given gender may register for.</summary>
		public static string[] CategoriesForGender(string? gender) => gender?.Trim().ToLowerInvariant() switch
		{
			"male" => new[] { "Men's", "Mixed" },
			"female" => new[] { "Women's", "Mixed" },
			_ => Array.Empty<string>()
		};

		public async Task<ServiceResult> RegisterAsync(int studentId, CreateRegistrationDTO dto)
		{
			await using var conn = db.Create();

			var valid = await conn.ExecuteScalarAsync<int>(@"
                SELECT CASE WHEN EXISTS (SELECT 1 FROM Sports WHERE Id = @SportId AND IsActive = 1)
                             AND EXISTS (SELECT 1 FROM SportCategories WHERE Id = @CategoryId AND IsActive = 1 AND Name IN ('Men''s', 'Women''s', 'Mixed'))
                            THEN 1 ELSE 0 END", new { dto.SportId, dto.CategoryId });
			if (valid == 0) return ServiceResult.Fail("That sport or category is not available.");

			// Men can join Men's and Mixed; women can join Women's and Mixed.
			var gender = await conn.ExecuteScalarAsync<string?>("SELECT Gender FROM Students WHERE Id = @StudentId", new { StudentId = studentId });
			if (string.IsNullOrWhiteSpace(gender))
				return ServiceResult.Fail("Set your gender in My Profile before registering for a sport.");
			var categoryName = await conn.ExecuteScalarAsync<string>("SELECT Name FROM SportCategories WHERE Id = @CategoryId", new { dto.CategoryId });
			if (!CategoriesForGender(gender).Contains(categoryName))
				return ServiceResult.Fail($"The {categoryName} category is not open to {gender.ToLowerInvariant()} students. You can join {string.Join(" or ", CategoriesForGender(gender))}.");

			var duplicates = await conn.ExecuteScalarAsync<int>(@"
                SELECT COUNT(*) FROM Registrations
                WHERE StudentId = @StudentId AND SportId = @SportId AND SportCategoryId = @CategoryId AND Status <> 'Rejected'",
				new { StudentId = studentId, dto.SportId, dto.CategoryId });
			if (duplicates > 0) return ServiceResult.Fail("You already registered for this sport and category.");

			await conn.ExecuteAsync(@"
                INSERT INTO Registrations (StudentId, SportId, SportCategoryId, Status)
                VALUES (@StudentId, @SportId, @CategoryId, 'Pending')",
				new { StudentId = studentId, dto.SportId, dto.CategoryId });

			return ServiceResult.Ok("Registration submitted. It is now pending approval.");
		}

		public async Task<ServiceResult> CancelRegistrationAsync(int studentId, int registrationId)
		{
			await using var conn = db.Create();
			var rows = await conn.ExecuteAsync(
				"DELETE FROM Registrations WHERE Id = @Id AND StudentId = @StudentId AND Status = 'Pending'",
				new { Id = registrationId, StudentId = studentId });
			return rows > 0
				? ServiceResult.Ok("Registration cancelled.")
				: ServiceResult.Fail("Only pending registrations can be cancelled.");
		}

		// --------------------------------------------------------------- Team
		public async Task<List<StudentTeamDTO>> GetTeamsAsync(int studentId)
		{
			await using var conn = db.Create();
			var teams = (await conn.QueryAsync<StudentTeamDTO>(TeamSql, new { StudentId = studentId })).ToList();

			foreach (var team in teams)
			{
				var members = await conn.QueryAsync<TeamMemberItemDTO>(@"
                    SELECT CONCAT(s.FirstName, ' ', s.LastName) AS Name, tm.Role
                    FROM TeamMembers tm
                    JOIN Students s ON s.Id = tm.StudentId
                    WHERE tm.TeamId = @TeamId
                    ORDER BY CASE WHEN tm.Role = 'Captain' THEN 0 ELSE 1 END, s.LastName, s.FirstName",
					new { team.TeamId });
				team.Members = members.ToList();
			}
			return teams;
		}

		// ---------------------------------------------- Schedule, results, etc.
		public async Task<List<HouseOptionDTO>> GetHousesAsync()
		{
			await using var conn = db.Create();
			return (await conn.QueryAsync<HouseOptionDTO>("SELECT Id, Name, Color FROM Houses ORDER BY Name")).ToList();
		}

		public async Task<List<MatchScheduleItemDTO>> GetSchedulesAsync(int? sportId = null, int? houseId = null)
		{
			await using var conn = db.Create();
			return (await conn.QueryAsync<MatchScheduleItemDTO>(
				ScheduleSql, new { SportId = sportId, HouseId = houseId })).ToList();
		}

		public async Task<List<MatchResultItemDTO>> GetResultsAsync()
		{
			const string sql = @"
                SELECT m.Id, sp.Name AS Sport, sc.Name AS Category,
                       hh.Name AS HomeHouse, hh.Color AS HomeColor,
                       ah.Name AS AwayHouse, ah.Color AS AwayColor,
                       r.HomeScore, r.AwayScore, m.ScheduledAt AS PlayedAt, m.Status
                FROM MatchSchedules m
                JOIN MatchResults r ON r.MatchScheduleId = m.Id
                JOIN Sports sp ON sp.Id = m.SportId
                JOIN SportCategories sc ON sc.Id = m.SportCategoryId
                JOIN Houses hh ON hh.Id = m.HomeHouseId
                JOIN Houses ah ON ah.Id = m.AwayHouseId
                ORDER BY m.ScheduledAt DESC";

			await using var conn = db.Create();
			return (await conn.QueryAsync<MatchResultItemDTO>(sql)).ToList();
		}

		public async Task<List<HouseStandingDTO>> GetStandingsAsync()
		{
			const string sql = @"
                SELECT hs.HouseId, h.Name AS House, h.Color, hs.Gold, hs.Silver, hs.Bronze, hs.Points
                FROM HouseStandings hs
                JOIN Houses h ON h.Id = hs.HouseId
                ORDER BY hs.Points DESC, hs.Gold DESC";

			await using var conn = db.Create();
			return (await conn.QueryAsync<HouseStandingDTO>(sql)).ToList();
		}

		public async Task<List<AnnouncementItemDTO>> GetAnnouncementsAsync(int top = 20)
		{
			await using var conn = db.Create();
			return (await conn.QueryAsync<AnnouncementItemDTO>(AnnouncementSql, new { Top = top })).ToList();
		}
	}
}