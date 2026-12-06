using Helper.Auth;

namespace BLL.Infrastructure.Auth
{
    /// <summary>
    /// A field group of plan section 4.5. Its name and its "who sees it" text are the SharedResource keys
    /// FieldGroup{Key} and FieldGroup{Key}Who.
    /// </summary>
    public sealed record FieldAccessRule(string Key, bool ViewIsLogged, params string[] Permissions);

    /// <summary>Plan section 4.5 as data, for the read-only "who sees what" tab. The API enforces it in the parts that return these fields.</summary>
    public static class FieldAccessMatrix
    {
        public static IReadOnlyList<FieldAccessRule> Rules { get; } =
        [
            new("Job", ViewIsLogged: false),
            new("Identity", ViewIsLogged: true, Permission.HrEmployee.ViewSensitive),
            new("Bank", ViewIsLogged: true, Permission.HrEmployee.ViewSensitive, Permission.HrPayroll.View),
            new("Salary", ViewIsLogged: true, Permission.HrPackage.View, Permission.HrPayroll.View),
            new("CostRate", ViewIsLogged: false, Permission.HrCostRate.View),
            new("Medical", ViewIsLogged: false, Permission.HrLeave.ViewAll),
            new("InterviewFeedback", ViewIsLogged: false, Permission.HrRecruitment.Manage),
            new("ExitInterview", ViewIsLogged: false, Permission.HrOffboarding.Manage),
        ];
    }
}
