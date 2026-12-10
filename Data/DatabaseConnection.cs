using Microsoft.Data.SqlClient;

namespace SportsUp.Data
{
    /// <summary>
    /// One place that knows the SQL Server connection string (appsettings.json -> DefaultConnection).
    /// Every service asks it for a connection and uses Dapper on top of it.
    /// </summary>
    public class DatabaseConnection
    {
        private readonly string _connectionString;

        public DatabaseConnection(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection is missing in appsettings.json.");
        }

        /// <summary>Returns a new, closed connection. Use it with "await using".</summary>
        public SqlConnection Create() => new(_connectionString);
    }
}
