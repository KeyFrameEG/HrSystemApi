using DAL;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    public static class LookupChoices
    {
        /// <summary>An active value of the category that applies to every country or to the employee's country.</summary>
        public static Task<bool> IsAvailableAsync(this Context context, int lookupId, string category, string? country) =>
            context.Lookups.AnyAsync(l => l.Id == lookupId && l.IsActive && l.Category.SystemKey == category
                && (l.CountryCode == null || l.CountryCode == country));
    }
}
