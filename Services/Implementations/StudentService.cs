using Dapper;
using Microsoft.Data.SqlClient;
using SportsUp.Data;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services.Implementations
{
    public class StudentService : IStudentService
    {
        private readonly DatabaseConnection _db;
        public StudentService(DatabaseConnection db) => _db = db;

        public async Task<List<Student>> GetAllAsync(string? houseName = null)
        {
            await using var db = _db.Create();
            return (await db.QueryAsync<Student>(@"
                SELECT s.Id, s.StudentNumber AS StudentId, s.FirstName, ISNULL(s.MiddleName, '') AS MiddleName, s.LastName,
                       ISNULL(s.Course, '') AS Course, ISNULL(s.Department, '') AS Department, ISNULL(h.Name, '') AS House
                FROM dbo.Students s LEFT JOIN dbo.Houses h ON h.HouseId = s.HouseId
                WHERE (@houseName IS NULL OR h.Name = @houseName)
                ORDER BY s.LastName, s.FirstName", new { houseName })).ToList();
        }

        public async Task<string?> SaveAsync(Student s)
        {
            if (string.IsNullOrWhiteSpace(s.StudentId)) return "Student ID is required.";
            if (string.IsNullOrWhiteSpace(s.FirstName) || string.IsNullOrWhiteSpace(s.LastName)) return "First and last name are required.";
            try
            {
                await using var db = _db.Create();
                var houseId = await db.ExecuteScalarAsync<int?>("SELECT HouseId FROM dbo.Houses WHERE Name = @House", new { s.House });
                var p = new { s.Id, s.StudentId, s.FirstName, s.MiddleName, s.LastName, s.Course, s.Department, houseId };

                if (s.Id == 0)
                    s.Id = await db.ExecuteScalarAsync<int>(
                        @"INSERT dbo.Students (StudentNumber, FirstName, MiddleName, LastName, Course, Department, HouseId)
                          OUTPUT INSERTED.Id VALUES (@StudentId, @FirstName, @MiddleName, @LastName, @Course, @Department, @houseId)", p);
                else
                    await db.ExecuteAsync(
                        @"UPDATE dbo.Students SET StudentNumber = @StudentId, FirstName = @FirstName, MiddleName = @MiddleName,
                                 LastName = @LastName, Course = @Course, Department = @Department, HouseId = @houseId
                          WHERE Id = @Id", p);
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, "That student ID already exists."); }
        }

        public async Task<string?> DeleteAsync(int id)
        {
            try
            {
                await using var db = _db.Create();
                await db.ExecuteAsync("DELETE FROM dbo.Students WHERE Id = @id", new { id });
                return null;
            }
            catch (SqlException ex) { return SqlErrors.Describe(ex, inUse: "This student has registrations. Delete those first."); }
        }
    }
}
