using System.Globalization;
using System.Reflection;
using System.Text.Json;
using DAL.Entities;
using DAL.Entities.Audit;
using DAL.Entities.Employees;
using DAL.Entities.Identity;
using DAL.Entities.Notifications;
using DAL.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace DAL.Audit
{
    /// <summary>
    /// Turns the changes about to be saved into AuditLog rows (SEC-04). Every entity is audited except the
    /// logs themselves and records the system writes for its own work (sessions, notifications and their
    /// settings, Identity's tokens and logins, the rows of an import file). An update is compared with the values in the database,
    /// because a record attached without tracking reports every field as changed. Fields that only
    /// follow other fields or count failed logins are left out; a password hash or an encrypted value is
    /// written as "***".
    /// </summary>
    public static class AuditTrail
    {
        public const string Masked = "***";

        private static readonly HashSet<Type> NotAudited =
        [
            typeof(AuditLog), typeof(SensitiveViewLog), typeof(UserSession), typeof(Notification), typeof(NotificationSetting),
            typeof(IdentityUserToken<string>), typeof(IdentityUserLogin<string>), typeof(ImportRow),
        ];

        private static readonly HashSet<string> IgnoredFields =
        [
            nameof(BaseEntity.CreatedBy), nameof(BaseEntity.CreatedAt), nameof(BaseEntity.UpdatedBy), nameof(BaseEntity.UpdatedAt),
            nameof(IdentityUser.SecurityStamp), nameof(IdentityUser.ConcurrencyStamp), nameof(IdentityUser.NormalizedUserName),
            nameof(IdentityUser.NormalizedEmail), nameof(IdentityRole.NormalizedName), nameof(IdentityUser.AccessFailedCount),
        ];

        private static readonly HashSet<string> MaskedFields = [nameof(IdentityUser.PasswordHash)];

        /// <summary>A change waiting for the save: an added record gets its key only then.</summary>
        public sealed class PendingEntry(EntityEntry entry, string action, List<FieldChange> changes)
        {
            public AuditLog ToLog() => new()
            {
                EntityType = entry.Metadata.ClrType.Name,
                EntityId = KeyOf(entry),
                Action = action,
                Changes = JsonSerializer.Serialize(changes),
            };
        }

        public sealed record FieldChange(string Field, string? Old, string? New);

        public static async Task<List<PendingEntry>> CaptureAsync(ChangeTracker tracker, CancellationToken cancellationToken)
        {
            var pending = new List<PendingEntry>();
            foreach (var entry in AuditedEntries(tracker))
            {
                var databaseValues = entry.State == EntityState.Modified ? await entry.GetDatabaseValuesAsync(cancellationToken) : null;
                AddIfChanged(pending, entry, databaseValues);
            }

            return pending;
        }

        public static List<PendingEntry> Capture(ChangeTracker tracker)
        {
            var pending = new List<PendingEntry>();
            foreach (var entry in AuditedEntries(tracker))
                AddIfChanged(pending, entry, entry.State == EntityState.Modified ? entry.GetDatabaseValues() : null);
            return pending;
        }

        private static List<EntityEntry> AuditedEntries(ChangeTracker tracker) =>
            tracker.Entries()
                .Where(e => (e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted) && !NotAudited.Contains(e.Metadata.ClrType))
                .ToList();

        private static void AddIfChanged(List<PendingEntry> pending, EntityEntry entry, PropertyValues? databaseValues)
        {
            var changes = FieldChanges(entry, databaseValues);
            if (entry.State == EntityState.Modified && changes.Count == 0)
                return;

            pending.Add(new PendingEntry(entry, ActionOf(entry, databaseValues), changes));
        }

        private static List<FieldChange> FieldChanges(EntityEntry entry, PropertyValues? databaseValues)
        {
            var changes = new List<FieldChange>();
            foreach (var property in entry.Properties.Where(p => !IgnoredFields.Contains(p.Metadata.Name)))
            {
                var old = entry.State switch
                {
                    EntityState.Added => null,
                    EntityState.Deleted => property.OriginalValue,
                    _ => databaseValues?[property.Metadata.Name],
                };
                var current = entry.State == EntityState.Deleted ? null : property.CurrentValue;
                if (Equals(old, current))
                    continue;

                var masked = MaskedFields.Contains(property.Metadata.Name) || property.Metadata.PropertyInfo?.GetCustomAttribute<EncryptedAttribute>() != null;
                changes.Add(new FieldChange(property.Metadata.Name, masked && old != null ? Masked : Format(old), masked && current != null ? Masked : Format(current)));
            }

            return changes;
        }

        /// <summary>A soft delete (IsDeleted set) is a delete in the log, as on the screens.</summary>
        private static string ActionOf(EntityEntry entry, PropertyValues? databaseValues) => entry.State switch
        {
            EntityState.Added => AuditActions.Created,
            EntityState.Deleted => AuditActions.Deleted,
            _ when entry.Entity is BaseEntity { IsDeleted: true } && databaseValues?[nameof(BaseEntity.IsDeleted)] is false => AuditActions.Deleted,
            _ => AuditActions.Updated,
        };

        private static string KeyOf(EntityEntry entry) =>
            string.Join(",", entry.Metadata.FindPrimaryKey()!.Properties.Select(p => Format(entry.Property(p.Name).CurrentValue)));

        private static string? Format(object? value) => value switch
        {
            null => null,
            DateTime date => date.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset date => date.ToString("O", CultureInfo.InvariantCulture),
            bool flag => flag ? "true" : "false",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
    }
}
