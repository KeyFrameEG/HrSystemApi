using Helper.Auth;

namespace BLL.Infrastructure.Employees
{
    /// <summary>Who a picker purpose returns: employees in service, employees of any status (records), or those whose service ended.</summary>
    public enum PickerKind
    {
        Work,
        Record,
        Rehire,
    }

    /// <summary>
    /// A purpose of the employee picker. Permissions: any of them opens it (none: every signed-in user).
    /// Colleagues: the user also finds the employees of their own company in service, outside their
    /// scope, since a delegate or a task's new owner is usually a colleague.
    /// </summary>
    public sealed record PickerPurpose(string Key, PickerKind Kind, bool Colleagues, params string[] Permissions);

    /// <summary>Plan section 2.11 and P3-A3: the fields that choose an employee, each with the screen's permission.</summary>
    public static class EmployeePickerPurposes
    {
        public const string Manager = "Manager";
        public const string DeviceUser = "DeviceUser";

        public static IReadOnlyList<PickerPurpose> All { get; } =
        [
            new(Manager, PickerKind.Work, false, Permission.HrEmployee.Add, Permission.HrEmployee.Edit, Permission.HrEmployee.JobChange),
            new("DepartmentHead", PickerKind.Work, false, Permission.HrOrg.Manage),
            new("SectorHead", PickerKind.Work, false, Permission.HrOrg.Manage),
            new("JobChange", PickerKind.Work, false, Permission.HrEmployee.JobChange),
            new("Asset", PickerKind.Work, false, Permission.HrAsset.Manage),
            new("LeaveDelegate", PickerKind.Work, true),
            new("ApprovalDelegation", PickerKind.Work, true),
            new("TaskReassignment", PickerKind.Work, true),
            new("Handover", PickerKind.Work, false, Permission.HrOffboarding.Manage),
            new("NamedApprover", PickerKind.Work, false, Permission.HrWorkflow.Manage),
            new("Package", PickerKind.Work, false, Permission.HrPackage.Manage),
            new(DeviceUser, PickerKind.Work, false, Permission.HrAttendance.Manage),
            new("Letter", PickerKind.Record, false, Permission.HrLetter.Issue),
            new("Document", PickerKind.Record, false, Permission.HrDocument.List, Permission.HrDocument.Manage),
            new("LeaveBalance", PickerKind.Record, false, Permission.HrLeave.ViewAll, Permission.HrLeave.Manage, Permission.HrLeave.AdjustBalance),
            new("Rehire", PickerKind.Rehire, false, Permission.HrEmployee.JobChange),
        ];

        public static PickerPurpose? Find(string? key) => All.FirstOrDefault(p => p.Key == key);
    }
}
