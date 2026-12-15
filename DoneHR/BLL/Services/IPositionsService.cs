using BLL.ViewModels.Organization;
using Helper;

namespace BLL.Services
{
    public interface IPositionsService : IScopedService
    {
        Task<List<PositionVM>> GetPositionsAsync(GetPositionsVM model);
        Task<int> AddPositionAsync(AddPositionVM model);
        Task EditPositionAsync(EditPositionVM model);
        Task SetPositionActiveAsync(SetPositionActiveVM model);

        /// <summary>Every role, system roles first, for the suggested role of a position.</summary>
        Task<List<RoleOptionVM>> GetRoleOptionsAsync();

        /// <summary>The band amounts are left null unless includeBands (the caller holds HrPackage.View).</summary>
        Task<List<GradeVM>> GetGradesAsync(GetGradesVM model, bool includeBands);

        Task<int> SaveGradeAsync(SaveGradeVM model);
    }
}
