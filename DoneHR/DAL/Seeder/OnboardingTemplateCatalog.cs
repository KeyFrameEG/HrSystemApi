using DAL.Entities.Employees;

namespace DAL.Seeder
{
    /// <summary>The starting onboarding template, added once when there is none; HR edits it from the settings.</summary>
    public static class OnboardingTemplateCatalog
    {
        public sealed record Entry(string TitleAr, string TitleEn, OnboardingOwnerKind OwnerKind, int OffsetDays, bool RequiresProof);

        public static readonly IReadOnlyList<Entry> Items =
        [
            new("استكمال بيانات ملف الموظف ووثائقه", "Complete the employee file and documents", OnboardingOwnerKind.Hr, 0, false),
            new("توقيع العقد وسياسات الشركة", "Sign the contract and the company policies", OnboardingOwnerKind.Hr, 0, true),
            new("تسجيل البصمة على جهاز الفرع", "Register the fingerprint on the branch device", OnboardingOwnerKind.Hr, 0, false),
            new("تسليم العهد وأدوات العمل", "Hand over the assets and work tools", OnboardingOwnerKind.Hr, 0, false),
            new("تعريف الموظف بالفريق وشرح مهامه", "Introduce the team and explain the role", OnboardingOwnerKind.LineManager, 1, false),
            new("اجتماع متابعة بعد الشهر الأول", "Follow-up meeting after the first month", OnboardingOwnerKind.LineManager, 30, false),
        ];
    }
}
