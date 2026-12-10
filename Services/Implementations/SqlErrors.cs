using Microsoft.Data.SqlClient;

namespace SportsUp.Services.Implementations
{
    /// <summary>Turns common SQL Server errors into messages a person can read.</summary>
    internal static class SqlErrors
    {
        public static string Describe(SqlException ex, string duplicate = "That name is already used.", string inUse = "It is still in use, so it cannot be removed.")
        {
            return ex.Number switch
            {
                2627 or 2601 => duplicate,
                547 => inUse,
                _ => "Database error: " + ex.Message
            };
        }
    }
}
