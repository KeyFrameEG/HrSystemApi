using Cat = Helper.Lookups.LookupCategoryKeys;
using Key = Helper.Lookups.LookupKeys;

namespace DAL.Seeder
{
    /// <summary>A seeded value: a system value when Key is set, otherwise a starting value the admin may rename or deactivate.</summary>
    public record LookupValueEntry(string? Key, string NameAr, string NameEn);

    public record LookupCategoryEntry(string Key, string NameAr, string NameEn, bool AllowsCustomValues, params LookupValueEntry[] Values);

    /// <summary>
    /// Every lookup category (SRS 6.3) with its values, in screen order. System values carry a key of
    /// Helper.Lookups.LookupKeys. Banks start empty: each country has its own banks.
    /// </summary>
    public static class LookupCatalog
    {
        public static IReadOnlyList<LookupCategoryEntry> Categories { get; } =
        [
            new(Cat.Nationality, "الجنسية", "Nationality", AllowsCustomValues: true,
                SystemValue(Key.Nationality.Egyptian, "مصري", "Egyptian"),
                SystemValue(Key.Nationality.Saudi, "سعودي", "Saudi"),
                StartingValue("إماراتي", "Emirati"),
                StartingValue("بحريني", "Bahraini"),
                StartingValue("كويتي", "Kuwaiti"),
                StartingValue("عماني", "Omani"),
                StartingValue("قطري", "Qatari"),
                StartingValue("يمني", "Yemeni"),
                StartingValue("أردني", "Jordanian"),
                StartingValue("فلسطيني", "Palestinian"),
                StartingValue("سوري", "Syrian"),
                StartingValue("لبناني", "Lebanese"),
                StartingValue("عراقي", "Iraqi"),
                StartingValue("سوداني", "Sudanese"),
                StartingValue("ليبي", "Libyan"),
                StartingValue("تونسي", "Tunisian"),
                StartingValue("جزائري", "Algerian"),
                StartingValue("مغربي", "Moroccan"),
                StartingValue("موريتاني", "Mauritanian"),
                StartingValue("صومالي", "Somali"),
                StartingValue("جيبوتي", "Djiboutian"),
                StartingValue("قمري", "Comorian"),
                StartingValue("هندي", "Indian"),
                StartingValue("باكستاني", "Pakistani"),
                StartingValue("بنغلاديشي", "Bangladeshi"),
                StartingValue("سريلانكي", "Sri Lankan"),
                StartingValue("نيبالي", "Nepalese"),
                StartingValue("فلبيني", "Filipino"),
                StartingValue("إندونيسي", "Indonesian"),
                StartingValue("أفغاني", "Afghan"),
                StartingValue("إثيوبي", "Ethiopian"),
                StartingValue("إريتري", "Eritrean"),
                StartingValue("كيني", "Kenyan"),
                StartingValue("نيجيري", "Nigerian"),
                StartingValue("تركي", "Turkish"),
                StartingValue("إيراني", "Iranian"),
                StartingValue("بريطاني", "British"),
                StartingValue("أمريكي", "American"),
                StartingValue("كندي", "Canadian"),
                StartingValue("فرنسي", "French"),
                StartingValue("ألماني", "German"),
                StartingValue("صيني", "Chinese")),

            new(Cat.Gender, "النوع", "Gender", AllowsCustomValues: false,
                SystemValue(Key.Gender.Male, "ذكر", "Male"),
                SystemValue(Key.Gender.Female, "أنثى", "Female")),

            new(Cat.MaritalStatus, "الحالة الاجتماعية", "Marital status", AllowsCustomValues: false,
                SystemValue(Key.MaritalStatus.Single, "أعزب", "Single"),
                SystemValue(Key.MaritalStatus.Married, "متزوج", "Married"),
                SystemValue(Key.MaritalStatus.Divorced, "مطلق", "Divorced"),
                SystemValue(Key.MaritalStatus.Widowed, "أرمل", "Widowed")),

            new(Cat.Religion, "الديانة", "Religion", AllowsCustomValues: true,
                SystemValue(Key.Religion.Muslim, "مسلم", "Muslim"),
                SystemValue(Key.Religion.Christian, "مسيحي", "Christian"),
                StartingValue("أخرى", "Other")),

            new(Cat.Bank, "البنوك", "Banks", AllowsCustomValues: true),

            new(Cat.DocumentType, "أنواع الوثائق", "Document types", AllowsCustomValues: true,
                SystemValue(Key.DocumentType.NationalId, "الهوية الوطنية", "National ID"),
                SystemValue(Key.DocumentType.Passport, "جواز السفر", "Passport"),
                SystemValue(Key.DocumentType.ResidencePermit, "الإقامة", "Residence permit"),
                SystemValue(Key.DocumentType.WorkPermit, "تصريح العمل", "Work permit"),
                SystemValue(Key.DocumentType.Letter, "خطاب", "Letter"),
                StartingValue("شهادة الميلاد", "Birth certificate"),
                StartingValue("شهادة المؤهل الدراسي", "Education certificate"),
                StartingValue("شهادة الموقف من التجنيد", "Military service status"),
                StartingValue("صحيفة الحالة الجنائية", "Criminal record certificate"),
                StartingValue("الشهادة الطبية", "Medical certificate")),

            new(Cat.EducationLevel, "المستوى التعليمي", "Education levels", AllowsCustomValues: true,
                StartingValue("أقل من الثانوية", "Below secondary"),
                StartingValue("الثانوية أو ما يعادلها", "Secondary or equivalent"),
                StartingValue("دبلوم", "Diploma"),
                StartingValue("بكالوريوس", "Bachelor's degree"),
                StartingValue("ماجستير", "Master's degree"),
                StartingValue("دكتوراه", "Doctorate")),

            new(Cat.Relationship, "صلة القرابة", "Relationships", AllowsCustomValues: true,
                SystemValue(Key.Relationship.Father, "الأب", "Father"),
                SystemValue(Key.Relationship.Mother, "الأم", "Mother"),
                SystemValue(Key.Relationship.Spouse, "الزوج أو الزوجة", "Spouse"),
                SystemValue(Key.Relationship.Son, "الابن", "Son"),
                SystemValue(Key.Relationship.Daughter, "الابنة", "Daughter"),
                SystemValue(Key.Relationship.Brother, "الأخ", "Brother"),
                SystemValue(Key.Relationship.Sister, "الأخت", "Sister"),
                StartingValue("أخرى", "Other")),

            new(Cat.AssetType, "أنواع الأصول", "Asset types", AllowsCustomValues: true,
                StartingValue("حاسب محمول", "Laptop"),
                StartingValue("هاتف محمول", "Mobile phone"),
                StartingValue("شريحة اتصال", "SIM card"),
                StartingValue("سيارة", "Car"),
                StartingValue("بطاقة دخول", "Access card"),
                StartingValue("أدوات ومعدات", "Tools and equipment")),

            new(Cat.TerminationReason, "أسباب انتهاء الخدمة", "Termination reasons", AllowsCustomValues: true,
                SystemValue(Key.TerminationReason.Resignation, "استقالة", "Resignation"),
                SystemValue(Key.TerminationReason.ContractEnd, "انتهاء مدة العقد", "End of contract"),
                SystemValue(Key.TerminationReason.EmployerTermination, "إنهاء الخدمة من صاحب العمل", "Termination by the employer"),
                SystemValue(Key.TerminationReason.DisciplinaryDismissal, "فصل تأديبي", "Disciplinary dismissal"),
                SystemValue(Key.TerminationReason.ProbationTermination, "إنهاء خلال فترة التجربة", "Termination during probation"),
                SystemValue(Key.TerminationReason.Retirement, "التقاعد", "Retirement"),
                SystemValue(Key.TerminationReason.Death, "الوفاة", "Death")),

            new(Cat.ContractType, "أنواع العقود", "Contract types", AllowsCustomValues: true,
                SystemValue(Key.ContractType.FixedTerm, "محدد المدة", "Fixed-term"),
                SystemValue(Key.ContractType.Indefinite, "غير محدد المدة", "Indefinite"),
                StartingValue("مؤقت أو موسمي", "Temporary or seasonal"),
                StartingValue("تدريب", "Training")),

            new(Cat.EmploymentType, "أنواع التوظيف", "Employment types", AllowsCustomValues: true,
                SystemValue(Key.EmploymentType.FullTime, "دوام كامل", "Full time"),
                SystemValue(Key.EmploymentType.PartTime, "دوام جزئي", "Part time"),
                SystemValue(Key.EmploymentType.Contractor, "متعاقد", "Contractor")),

            new(Cat.HrRequestCategory, "فئات الطلبات", "Request categories", AllowsCustomValues: false,
                SystemValue(Key.HrRequestCategory.SalaryCertificate, "شهادة راتب", "Salary certificate"),
                SystemValue(Key.HrRequestCategory.ExperienceCertificate, "شهادة خبرة", "Experience certificate"),
                SystemValue(Key.HrRequestCategory.DataChange, "تعديل بيانات", "Data change"),
                SystemValue(Key.HrRequestCategory.LoanOrAdvance, "قرض أو سلفة", "Loan or advance"),
                SystemValue(Key.HrRequestCategory.BusinessTrip, "مهمة عمل", "Business trip"),
                SystemValue(Key.HrRequestCategory.ExpenseClaim, "استرداد مصروفات", "Expense claim"),
                SystemValue(Key.HrRequestCategory.Resignation, "استقالة", "Resignation")),
        ];

        private static LookupValueEntry SystemValue(string key, string nameAr, string nameEn) => new(key, nameAr, nameEn);

        private static LookupValueEntry StartingValue(string nameAr, string nameEn) => new(null, nameAr, nameEn);
    }
}
