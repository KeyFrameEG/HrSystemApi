namespace DAL.Seeder
{
    /// <summary>
    /// What each supported country gets besides its settings' starting values: its banks as values of the
    /// Bank list, added when the country is set up. Leave policies, holidays, payroll rules, and the bank
    /// file format are added here by their parts.
    /// </summary>
    public static class CountryTemplates
    {
        public sealed record BankEntry(string NameAr, string NameEn);

        public static IReadOnlyList<BankEntry> Banks(string country) => country == Countries.Saudi ? SaudiBanks : EgyptianBanks;

        private static readonly BankEntry[] EgyptianBanks =
        [
            new("البنك الأهلي المصري", "National Bank of Egypt"),
            new("بنك مصر", "Banque Misr"),
            new("البنك التجاري الدولي", "Commercial International Bank (CIB)"),
            new("بنك القاهرة", "Banque du Caire"),
            new("بنك QNB مصر", "QNB Egypt"),
            new("بنك الإسكندرية", "Bank of Alexandria"),
            new("بنك HSBC مصر", "HSBC Egypt"),
            new("البنك العربي الأفريقي الدولي", "Arab African International Bank"),
            new("بنك فيصل الإسلامي المصري", "Faisal Islamic Bank of Egypt"),
            new("بنك الإمارات دبي الوطني مصر", "Emirates NBD Egypt"),
            new("بنك كريدي أجريكول مصر", "Crédit Agricole Egypt"),
            new("مصرف أبوظبي الإسلامي مصر", "Abu Dhabi Islamic Bank Egypt"),
        ];

        private static readonly BankEntry[] SaudiBanks =
        [
            new("البنك الأهلي السعودي", "Saudi National Bank"),
            new("مصرف الراجحي", "Al Rajhi Bank"),
            new("بنك الرياض", "Riyad Bank"),
            new("البنك السعودي الأول", "Saudi Awwal Bank (SAB)"),
            new("البنك السعودي الفرنسي", "Banque Saudi Fransi"),
            new("البنك العربي الوطني", "Arab National Bank"),
            new("مصرف الإنماء", "Alinma Bank"),
            new("بنك الجزيرة", "Bank AlJazira"),
            new("بنك البلاد", "Bank Albilad"),
            new("البنك السعودي للاستثمار", "Saudi Investment Bank"),
            new("بنك الخليج الدولي السعودية", "Gulf International Bank Saudi Arabia"),
        ];
    }
}
