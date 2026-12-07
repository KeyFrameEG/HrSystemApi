using System.Security.Claims;
using BLL.Infrastructure.Files;
using DAL.Entities.Files;

namespace API.Services.Files
{
    /// <summary>
    /// Who may open one private file (pattern of Done's FileAccessRules): a System Admin opens every
    /// file; anyone else only through the rule its area registered. An area with no rule yet opens for
    /// System Admins only.
    /// </summary>
    public class FileAccessRules
    {
        private readonly Dictionary<string, IFileAccessRule> _rulesByArea;

        public FileAccessRules(IEnumerable<IFileAccessRule> rules)
        {
            _rulesByArea = rules.ToDictionary(rule => rule.Area.Key);
        }

        public async Task<bool> MayOpenAsync(ClaimsPrincipal user, StoredFile file)
        {
            if (user.IsSystemAdmin())
                return true;

            return _rulesByArea.TryGetValue(file.Area, out var rule) && await rule.CanOpenAsync(user, file);
        }
    }
}
