using SportsUp.Services.Interfaces;

namespace SportsUp.Data
{
    public static class DbSeeder
    {
        /// <summary>Creates the first Admin account when the database has none. Never stops the app from starting.</summary>
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
            try
            {
                var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
                await auth.EnsureAdminAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not seed the admin account. Run Database/SportsUpDb.sql first.");
            }
        }
    }
}
