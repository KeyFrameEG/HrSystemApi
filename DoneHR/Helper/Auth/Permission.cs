using System.Reflection;

namespace Helper.Auth
{
    /// <summary>
    /// Every permission key (plan section 4.2), one nested class per area. Each key is also the name of
    /// its authorization policy, and DAL.Seeder.PermissionCatalog gives each one its names on screen.
    /// </summary>
    public static partial class Permission
    {
        public static class HrUsers { public const string Manage = "HrUsers.Manage"; }
        public static class HrRoles { public const string Manage = "HrRoles.Manage"; }
        public static class HrSettings { public const string Manage = "HrSettings.Manage"; }
        public static class HrAudit { public const string View = "HrAudit.View"; }
        public static class HrDashboard { public const string View = "HrDashboard.View"; }
        public static class HrOrg { public const string Manage = "HrOrg.Manage"; }

        public static class HrEmployee
        {
            public const string List = "HrEmployee.List";
            public const string ViewAll = "HrEmployee.ViewAll";
            public const string Add = "HrEmployee.Add";
            public const string Edit = "HrEmployee.Edit";
            public const string Delete = "HrEmployee.Delete";
            public const string ViewSensitive = "HrEmployee.ViewSensitive";
            public const string JobChange = "HrEmployee.JobChange";
            public const string Import = "HrEmployee.Import";
        }

        public static class HrContract
        {
            public const string List = "HrContract.List";
            public const string Manage = "HrContract.Manage";
        }

        public static class HrDocument
        {
            public const string List = "HrDocument.List";
            public const string Manage = "HrDocument.Manage";
        }

        public static class HrLetter { public const string Issue = "HrLetter.Issue"; }
        public static class HrAsset { public const string Manage = "HrAsset.Manage"; }
        public static class HrOnboarding { public const string Manage = "HrOnboarding.Manage"; }
        public static class HrOffboarding { public const string Manage = "HrOffboarding.Manage"; }

        public static class HrRequest
        {
            public const string ViewAll = "HrRequest.ViewAll";
            public const string SubmitOnBehalf = "HrRequest.SubmitOnBehalf";
        }

        public static class HrRequestType { public const string Manage = "HrRequestType.Manage"; }
        public static class HrWorkflow { public const string Manage = "HrWorkflow.Manage"; }

        public static class HrLeave
        {
            public const string ViewAll = "HrLeave.ViewAll";
            public const string Manage = "HrLeave.Manage";
            public const string AdjustBalance = "HrLeave.AdjustBalance";
        }

        public static class HrLeaveType { public const string Manage = "HrLeaveType.Manage"; }
        public static class HrHoliday { public const string Manage = "HrHoliday.Manage"; }

        public static class HrAttendance
        {
            public const string ViewAll = "HrAttendance.ViewAll";
            public const string Manage = "HrAttendance.Manage";
            public const string Correct = "HrAttendance.Correct";
        }

        public static class HrShift { public const string Manage = "HrShift.Manage"; }

        public static class HrTimesheet
        {
            public const string ViewAll = "HrTimesheet.ViewAll";
            public const string Approve = "HrTimesheet.Approve";
        }

        public static class HrPayComponent { public const string Manage = "HrPayComponent.Manage"; }

        public static class HrPackage
        {
            public const string View = "HrPackage.View";
            public const string Manage = "HrPackage.Manage";
        }

        public static class HrCostRate
        {
            public const string View = "HrCostRate.View";
            public const string Manage = "HrCostRate.Manage";
        }

        public static class HrLoan { public const string Manage = "HrLoan.Manage"; }

        public static class HrPayroll
        {
            public const string View = "HrPayroll.View";
            public const string Prepare = "HrPayroll.Prepare";
            public const string Approve = "HrPayroll.Approve";
            public const string Publish = "HrPayroll.Publish";
            public const string Export = "HrPayroll.Export";
        }

        public static class HrAppraisal
        {
            public const string Manage = "HrAppraisal.Manage";
            public const string Calibrate = "HrAppraisal.Calibrate";
        }

        public static class HrRecruitment { public const string Manage = "HrRecruitment.Manage"; }

        public static class HrReports
        {
            public const string View = "HrReports.View";
            public const string Payroll = "HrReports.Payroll";
        }

        public static class HrAi { public const string Use = "HrAi.Use"; }

        /// <summary>Every key declared in the nested classes, read once.</summary>
        public static IReadOnlyList<string> All { get; } = typeof(Permission)
            .GetNestedTypes()
            .SelectMany(area => area.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();
    }
}
