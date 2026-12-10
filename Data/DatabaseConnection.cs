using Microsoft.Data.SqlClient;

namespace SportsUp.Data
{
    /// <summary>Creates SQL Server connections (use with Dapper). Register as a singleton.</summary>
    public class DatabaseConnection(IConfiguration config)
    {
        private readonly string _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing in appsettings.json.");

        /// <summary>Returns a NEW, unopened connection. Dapper opens it automatically.</summary>
        public SqlConnection Create() => new(_connectionString);
    }
}
