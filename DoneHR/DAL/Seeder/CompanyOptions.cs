namespace DAL.Seeder
{
    /// <summary>
    /// Section "Company": the country a new installation is set up for ("EG" or "SA"). It is read once,
    /// when the database has no settings yet; after that the stored country is the company's.
    /// </summary>
    public class CompanyOptions
    {
        public const string Section = "Company";

        public string? Country { get; set; }
    }
}
