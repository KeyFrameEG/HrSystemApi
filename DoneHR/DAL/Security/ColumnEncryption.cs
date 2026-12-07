using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DAL.Security
{
    /// <summary>
    /// Marks a column that is encrypted at rest (identity numbers, IBAN, salary amounts; SEC-03). The
    /// database holds only ciphertext, so the column cannot be searched or sorted; keep a separate masked
    /// column (such as the last four digits) where a screen needs to show or find part of it. The audit
    /// log writes its values as "***".
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class EncryptedAttribute : Attribute
    {
    }

    /// <summary>
    /// The value converters of encrypted columns. EF builds the model once for every context, outside
    /// dependency injection, so the API hands the Data Protection functions in at start (Configure); the
    /// keys stay outside the database. A string or a decimal is stored as protected text.
    /// </summary>
    public static class ColumnEncryption
    {
        private static Func<string, string>? _protect;
        private static Func<string, string>? _unprotect;

        public static void Configure(Func<string, string> protect, Func<string, string> unprotect)
        {
            _protect = protect;
            _unprotect = unprotect;
        }

        public static ValueConverter? ConverterFor(Type propertyType) =>
            propertyType == typeof(string) ? StringConverter
            : propertyType == typeof(decimal) ? DecimalConverter
            : propertyType == typeof(decimal?) ? NullableDecimalConverter
            : null;

        private static readonly ValueConverter<string, string> StringConverter = new(
            value => Protect(value),
            stored => Unprotect(stored));

        private static readonly ValueConverter<decimal, string> DecimalConverter = new(
            value => Protect(value.ToString(CultureInfo.InvariantCulture)),
            stored => decimal.Parse(Unprotect(stored), CultureInfo.InvariantCulture));

        private static readonly ValueConverter<decimal?, string?> NullableDecimalConverter = new(
            value => value == null ? null : Protect(value.Value.ToString(CultureInfo.InvariantCulture)),
            stored => stored == null ? null : decimal.Parse(Unprotect(stored), CultureInfo.InvariantCulture));

        private static string Protect(string value) =>
            (_protect ?? throw NotConfigured())(value);

        private static string Unprotect(string stored) =>
            (_unprotect ?? throw NotConfigured())(stored);

        private static InvalidOperationException NotConfigured() =>
            new("Column encryption is not configured; the API calls ColumnEncryption.Configure at start.");
    }
}
