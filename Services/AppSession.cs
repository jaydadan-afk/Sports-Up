using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace SportsUp.Services
{
    /// <summary>
    /// Keeps the signed-in user for one browser tab (Blazor Server). The JWT is stored encrypted in
    /// the browser's session storage, so a page refresh does not sign the user out.
    /// </summary>
    public class AppSession(ProtectedSessionStorage storage)
    {
        private const string StorageKey = "sportsup.token";
        private bool _loaded;

        public string? Token { get; private set; }
        public string? Role { get; private set; }
        public string FullName { get; private set; } = string.Empty;
        public int StudentId { get; private set; }

        public bool IsSignedIn => Token is not null;
        public bool IsStudent => IsSignedIn && Role == "Student" && StudentId > 0;
        public bool IsAdmin => IsSignedIn && Role == "Admin";

        public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        public string Initials => string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0])));

        /// <summary>Loads the token from browser storage once. Call from OnInitializedAsync.</summary>
        public async Task InitAsync()
        {
            if (_loaded) return;
            try
            {
                var stored = await storage.GetAsync<string>(StorageKey);
                if (stored.Success && !string.IsNullOrEmpty(stored.Value)) Apply(stored.Value);
                _loaded = true;
            }
            catch (InvalidOperationException) { /* JS not available yet (prerendering): try again later */ }
            catch (CryptographicException) { await storage.DeleteAsync(StorageKey); _loaded = true; }
        }

        public async Task SignInAsync(string token)
        {
            Apply(token);
            await storage.SetAsync(StorageKey, token);
            _loaded = true;
        }

        public async Task SignOutAsync()
        {
            Token = null; Role = null; FullName = string.Empty; StudentId = 0;
            await storage.DeleteAsync(StorageKey);
            _loaded = true;
        }

        private void Apply(string token)
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            if (jwt.ValidTo < DateTime.UtcNow) return;       // expired: stay signed out

            string? Claim(string type) => jwt.Claims.FirstOrDefault(c => c.Type == type)?.Value;

            Token = token;
            Role = Claim("role");
            FullName = Claim("fullName") ?? Claim("name") ?? string.Empty;
            StudentId = int.TryParse(Claim("studentId"), out var id) ? id : 0;
        }
    }
}
