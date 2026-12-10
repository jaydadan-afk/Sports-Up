using Mapster;
using SportsUp.DTOs;
using SportsUp.Models;

namespace SportsUp.Mapping
{
    /// <summary>Mapster rules. Call Register() once, before builder.Services.AddMapster().</summary>
    public static class MapsterConfig
    {
        public static void Register()
        {
            TypeAdapterConfig<Student, StudentProfileDTO>
                .NewConfig()
                .Map(dest => dest.FullName, src => src.FirstName + " " + src.LastName);
        }
    }
}
