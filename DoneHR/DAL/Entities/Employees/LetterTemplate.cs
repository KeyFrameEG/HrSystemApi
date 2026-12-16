namespace DAL.Entities.Employees
{
    /// <summary>
    /// The template of a letter type in one language: an HTML body with {{placeholders}}. The seeder adds a
    /// starting template for every type and language; HR edits them. The company's header, footer, and logo
    /// are added around the body when a letter is made.
    /// </summary>
    public class LetterTemplate : BaseEntity
    {
        public LetterType Type { get; set; }
        public string Language { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
    }

    public enum LetterType
    {
        Offer,
        SalaryCertificate,
        ExperienceCertificate,
        Warning,
        Contract,
    }

    public static class LetterLanguages
    {
        public const string Arabic = "ar";
        public const string English = "en";
        public static readonly string[] All = [Arabic, English];
    }
}
