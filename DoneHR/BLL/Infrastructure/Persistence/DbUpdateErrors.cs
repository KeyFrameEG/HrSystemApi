using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Persistence
{
    public static class DbUpdateErrors
    {
        /// <summary>
        /// SQL Server refused the row because a unique index or key already has its value (errors 2601 and 2627).
        /// Two requests that pass the same "name is free" check at once end here: the second one to save.
        /// </summary>
        public static bool IsUniqueViolation(this DbUpdateException exception) =>
            exception.InnerException is SqlException { Number: 2601 or 2627 };

        /// <summary>A unique violation of the named index; the database error names the index in quotes.</summary>
        public static bool IsUniqueViolation(this DbUpdateException exception, string indexName) =>
            exception.IsUniqueViolation() && exception.InnerException!.Message.Contains($"'{indexName}'", StringComparison.Ordinal);
    }
}
