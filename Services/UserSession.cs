using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using SportsUp.Models;
using SportsUp.Services.Interfaces;

namespace SportsUp.Services
{
    /// <summary>
    /// Remembers who is signed in for this browser tab (scoped = one per Blazor circuit).
    /// The value is encrypted by ASP.NET in session storage, so it survives a page refresh
    /// but cannot be edited by the user.
    /// </summary>
    public class UserSession
    {
        private const string Key = "sportsup.user";
        private readonly ProtectedSessionStorage _storage;

        public UserSession(ProtectedSessionStorage storage) => _storage = storage;

        public SessionUser? User { get; private set; }
        public bool IsLoaded { get; private set; }

        /// <summary>Call from OnAfterRenderAsync (JS is not available while pre-rendering).</summary>
        public async Task<SessionUser?> RestoreAsync()
        {
            if (IsLoaded) return User;
            try
            {
                var result = await _storage.GetAsync<SessionUser>(Key);
                User = result.Success ? result.Value : null;
            }
            catch
            {
                User = null;      // tampered or expired value: treat as signed out
            }
            IsLoaded = true;
            return User;
        }

        public async Task SignInAsync(SessionUser user)
        {
            User = user;
            IsLoaded = true;
            await _storage.SetAsync(Key, user);
        }

        public async Task SignOutAsync()
        {
            User = null;
            IsLoaded = true;
            try { await _storage.DeleteAsync(Key); } catch { /* nothing stored */ }
        }

        /// <summary>The page each role starts on after signing in.</summary>
        public static string HomeFor(string role) => role switch
        {
            Roles.Admin => "admin/dashboard",
            Roles.Coordinator => "coordinator/dashboard",
            _ => "login"          // student portal is not built yet
        };
    }
}
