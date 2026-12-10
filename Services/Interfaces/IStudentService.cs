using SportsUp.Models;

namespace SportsUp.Services.Interfaces
{
    public interface IStudentService
    {
        Task<List<Student>> GetAllAsync(string? houseName = null);
        Task<string?> SaveAsync(Student student);                         // insert when Id = 0, otherwise update
        Task<string?> DeleteAsync(int id);
    }
}
