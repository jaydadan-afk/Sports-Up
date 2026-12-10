using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SportsUp.Models;

namespace SportsUp.Services
{
    /// <summary>Creates JWT tokens. Settings come from the "Jwt" section of appsettings.json.</summary>
    public class TokenServices(IConfiguration config)
    {
        public (string Token, DateTime ExpiresAt) CreateToken(User user, string fullName, int? studentRecordId)
        {
            var key = config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing in appsettings.json.");
            var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
            var expires = DateTime.UtcNow.AddMinutes(int.TryParse(config["Jwt:ExpireMinutes"], out var m) ? m : 120);

            // Short claim names on purpose ("role", "name") - Program.cs reads them back the same way.
            var claims = new List<Claim>
            {
                new("sub", user.Id.ToString()),
                new("name", user.Username),
                new("fullName", fullName),
                new("email", user.Email),
                new("role", user.Role)
            };
            if (studentRecordId.HasValue)
                claims.Add(new Claim("studentId", studentRecordId.Value.ToString()));

            var jwt = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims, expires: expires, signingCredentials: creds);
            return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
        }
    }
}
