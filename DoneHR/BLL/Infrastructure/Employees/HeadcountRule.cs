using BLL.Infrastructure.Settings;
using DAL.Seeder;
using Helper;
using Helper.Exceptions;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// Going over a position's approved headcount follows Org.HeadcountOverflow: Warn lets the change through
    /// and the caller says so, Block refuses it (409 PositionOverHeadcount).
    /// </summary>
    public interface IHeadcountRule : IScopedService
    {
        /// <summary>True when the holders go over the approved headcount and the setting only warns.</summary>
        Task<bool> CheckAsync(int holders, int approvedHeadcount);
    }

    public class HeadcountRule : IHeadcountRule
    {
        public const string Block = "Block";

        private readonly IHrSettings _settings;

        public HeadcountRule(IHrSettings settings)
        {
            _settings = settings;
        }

        public async Task<bool> CheckAsync(int holders, int approvedHeadcount)
        {
            if (holders <= approvedHeadcount)
                return false;
            if (await _settings.GetAsync(SettingKeys.HeadcountOverflow) == Block)
                throw new ConflictException("PositionOverHeadcount");
            return true;
        }
    }
}
