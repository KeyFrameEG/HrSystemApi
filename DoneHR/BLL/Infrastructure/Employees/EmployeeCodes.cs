using System.Data;
using System.Text.RegularExpressions;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL.Config.Employees;
using DAL.Seeder;
using Helper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// Employee codes from the pattern General.EmployeeCodePattern ("EMP-{0000}") and one database sequence
    /// for every company. A number is taken by the call that gets it, so two requests never get one code and
    /// a code is never given again, even when its file is not saved.
    /// </summary>
    public interface IEmployeeCodes : IScopedService
    {
        /// <summary>The next free code: a number whose code is already used (typed by hand) is skipped.</summary>
        Task<string> NextAsync();
    }

    public partial class EmployeeCodes : IEmployeeCodes
    {
        private readonly IUnitOfWork _uow;
        private readonly IHrSettings _settings;

        public EmployeeCodes(IUnitOfWork uow, IHrSettings settings)
        {
            _uow = uow;
            _settings = settings;
        }

        public async Task<string> NextAsync()
        {
            var pattern = await _settings.GetAsync(SettingKeys.EmployeeCodePattern);
            while (true)
            {
                var code = Format(pattern, await NextNumberAsync());
                if (!await _uow.DbContext.Employees.IgnoreQueryFilters().AnyAsync(e => e.Code == code))
                    return code;
            }
        }

        /// <summary>SQL Server allows NEXT VALUE FOR only in a plain statement, not in the subquery EF wraps a query in.</summary>
        private async Task<long> NextNumberAsync()
        {
            var number = new SqlParameter("@number", SqlDbType.BigInt) { Direction = ParameterDirection.Output };
            await _uow.DbContext.Database.ExecuteSqlRawAsync($"SET @number = NEXT VALUE FOR dbo.{EmployeeConfig.CodeSequence};", number);
            return (long)number.Value;
        }

        /// <summary>The placeholder's zeros are the least digits: "EMP-{0000}" gives EMP-0007 and EMP-12345.</summary>
        public static string Format(string pattern, long number) =>
            Placeholder().Replace(pattern, match => number.ToString().PadLeft(match.Length - 2, '0'), 1);

        [GeneratedRegex(@"\{0+\}")]
        private static partial Regex Placeholder();
    }
}
