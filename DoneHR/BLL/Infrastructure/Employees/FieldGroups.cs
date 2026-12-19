using System.Reflection;
using BLL.Infrastructure.Audit;
using BLL.Infrastructure.Auth;
using BLL.MangmentOpreation;
using Helper;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>Marks a view model property as part of a field group of plan section 4.5 (a FieldAccessMatrix key).</summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class FieldGroupAttribute : Attribute
    {
        public FieldGroupAttribute(string key)
        {
            Key = key;
        }

        public string Key { get; }
    }

    /// <summary>
    /// The one step that applies the field groups to an employee's data before it leaves the API: the
    /// properties of a group the user may not see become null (never masked on the client), and each
    /// logged group that is shown with a value is written to the sensitive view log (SEC-04).
    /// </summary>
    public interface IFieldGroupFilter : IScopedService
    {
        Task ApplyAsync<T>(T model, int employeeId) where T : class;
    }

    public class FieldGroupFilter : IFieldGroupFilter
    {
        private readonly IUnitOfWork _uow;
        private readonly ICurrentUser _currentUser;
        private readonly ISensitiveViewLogger _viewLogger;
        private int? _viewerEmployeeId;
        private bool _viewerLoaded;

        public FieldGroupFilter(IUnitOfWork uow, ICurrentUser currentUser, ISensitiveViewLogger viewLogger)
        {
            _uow = uow;
            _currentUser = currentUser;
            _viewLogger = viewLogger;
        }

        public async Task ApplyAsync<T>(T model, int employeeId) where T : class
        {
            var isOwner = await ViewerEmployeeIdAsync() == employeeId;
            var shown = new HashSet<FieldAccessRule>();
            foreach (var (property, rule) in GroupedProperties(typeof(T)))
            {
                if (!CanSee(rule, isOwner))
                    property.SetValue(model, null);
                else if (rule.ViewIsLogged && property.GetValue(model) != null)
                    shown.Add(rule);
            }

            foreach (var rule in shown)
                await _viewLogger.LogAsync(employeeId, rule.Key);
        }

        private bool CanSee(FieldAccessRule rule, bool isOwner) =>
            rule.Permissions.Length == 0
            || (isOwner && rule.OwnerSees)
            || _currentUser.IsSystemAdmin
            || _currentUser.HasAnyPermission(rule.Permissions);

        private async Task<int?> ViewerEmployeeIdAsync()
        {
            if (!_viewerLoaded)
            {
                var userId = _currentUser.UserId;
                _viewerEmployeeId = userId == null
                    ? null
                    : await _uow.DbContext.Users.Where(u => u.Id == userId).Select(u => u.EmployeeId).FirstOrDefaultAsync();
                _viewerLoaded = true;
            }
            return _viewerEmployeeId;
        }

        /// <summary>A grouped property must accept null, since hiding it means removing its value.</summary>
        private static IEnumerable<(PropertyInfo Property, FieldAccessRule Rule)> GroupedProperties(Type type)
        {
            foreach (var property in type.GetProperties())
            {
                var key = property.GetCustomAttribute<FieldGroupAttribute>()?.Key;
                if (key == null)
                    continue;
                if (property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) == null)
                    throw new InvalidOperationException($"{type.Name}.{property.Name}: a field group property must be nullable.");
                var rule = FieldAccessMatrix.Rules.FirstOrDefault(r => r.Key == key)
                    ?? throw new InvalidOperationException($"{type.Name}.{property.Name}: unknown field group {key}.");
                yield return (property, rule);
            }
        }
    }
}
