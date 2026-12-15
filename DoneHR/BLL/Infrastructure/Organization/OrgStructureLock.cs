using BLL.MangmentOpreation;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Organization
{
    /// <summary>
    /// Serializes the changes that depend on the rest of the structure (a sector's company, a
    /// department's parent, sector, and cost center, and every activation or deactivation), so two
    /// requests at once cannot build a loop or leave an active record under one that was just
    /// deactivated. Call it inside a transaction; the lock ends with it.
    /// </summary>
    public static class OrgStructureLock
    {
        private const string LockSql =
            "DECLARE @result int; " +
            "EXEC @result = sp_getapplock @Resource = N'HrOrg.Structure', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000; " +
            "IF @result < 0 THROW 50000, 'The organization structure lock was not granted.', 1;";

        public static Task AcquireAsync(IUnitOfWork uow) => uow.DbContext.Database.ExecuteSqlRawAsync(LockSql);
    }
}
