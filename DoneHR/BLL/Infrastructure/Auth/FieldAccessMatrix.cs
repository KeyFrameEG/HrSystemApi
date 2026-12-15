using Helper.Auth;

namespace BLL.Infrastructure.Auth
{
    /// <summary>
    /// A field group of plan section 4.5. Its name and its "who sees it" text are the SharedResource keys
    /// FieldGroup{Key} and FieldGroup{Key}Who. OwnerSees: the employee sees the group in their own file.
    /// A group without permissions is seen by everyone in scope.
    /// </summary>
    public sealed record FieldAccessRule(string Key, bool ViewIsLogged, bool OwnerSees, params string[] Permissions);

    /// <summary>Plan section 4.5 as data: the read-only "who sees what" tab, and the rules FieldGroupFilter applies.</summary>
    public static class FieldAccessMatrix
    {
        public static IReadOnlyList<FieldAccessRule> Rules { get; } =
        [
            new("Job", ViewIsLogged: false, OwnerSees: true),
            new("Identity", ViewIsLogged: true, OwnerSees: true, Permission.HrEmployee.ViewSensitive),
            new("Bank", ViewIsLogged: true, OwnerSees: true, Permission.HrEmployee.ViewSensitive, Permission.HrPayroll.View),
            new("Salary", ViewIsLogged: true, OwnerSees: true, Permission.HrPackage.View, Permission.HrPayroll.View),
            new("CostRate", ViewIsLogged: false, OwnerSees: false, Permission.HrCostRate.View),
            new("Medical", ViewIsLogged: false, OwnerSees: true, Permission.HrLeave.ViewAll),
            new("InterviewFeedback", ViewIsLogged: false, OwnerSees: false, Permission.HrRecruitment.Manage),
            new("ExitInterview", ViewIsLogged: false, OwnerSees: false, Permission.HrOffboarding.Manage),
        ];
    }
}
