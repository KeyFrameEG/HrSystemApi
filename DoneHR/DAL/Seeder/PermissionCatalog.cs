using Helper.Auth;
using static Helper.Auth.SystemRoleKeys;

namespace DAL.Seeder
{
    public record SystemRoleEntry(string Key, string NameAr, string NameEn);

    /// <summary>One permission, its names on screen, and the system roles that get it by default (plan section 4.4).</summary>
    public record PermissionEntry(string Key, string NameAr, string NameEn, params string[] DefaultRoles);

    public record PermissionGroupEntry(string Key, string NameAr, string NameEn, params PermissionEntry[] Permissions);

    /// <summary>The system roles of plan section 4.1, in the order they are created.</summary>
    public static class SystemRoleCatalog
    {
        public static IReadOnlyList<SystemRoleEntry> Roles { get; } =
        [
            new(SystemAdmin, "مسؤول النظام", "System Admin"),
            new(HrManager, "مسؤول الموارد البشرية", "HR Manager"),
            new(HrSpecialist, "أخصائي الموارد البشرية", "HR Specialist"),
            new(PayrollOfficer, "مسؤول الرواتب", "Payroll Officer"),
            new(FinanceApprover, "المعتمد المالي", "Finance Approver"),
            new(Employee, "الموظف", "Employee"),
        ];
    }

    /// <summary>
    /// Every permission of Helper.Auth.Permission with its names and group, in screen order. System Admin
    /// gets every permission, so it is not listed in DefaultRoles. The seeder refuses to start when a
    /// key of Permission is missing here.
    /// </summary>
    public static class PermissionCatalog
    {
        public static IReadOnlyList<PermissionGroupEntry> Groups { get; } =
        [
            new("Administration", "الإدارة والصلاحيات", "Administration",
                new(Permission.HrUsers.Manage, "إدارة المستخدمين", "Manage users"),
                new(Permission.HrRoles.Manage, "إدارة الأدوار والصلاحيات", "Manage roles and permissions"),
                new(Permission.HrSettings.Manage, "إدارة الإعدادات والبيانات الأساسية", "Manage settings and lookups", HrManager),
                new(Permission.HrAudit.View, "عرض سجل التدقيق", "View the audit log")),

            new("Dashboard", "لوحة المتابعة", "Dashboard",
                new PermissionEntry(Permission.HrDashboard.View, "عرض لوحة الموارد البشرية", "View the HR dashboard", HrManager, HrSpecialist)),

            new("Organization", "الهيكل التنظيمي", "Organization",
                new PermissionEntry(Permission.HrOrg.Manage, "إدارة الهيكل التنظيمي", "Manage the organization structure", HrManager)),

            new("Employees", "الموظفون", "Employees",
                new(Permission.HrEmployee.List, "عرض الموظفين ضمن النطاق", "List employees within scope", HrManager, HrSpecialist, PayrollOfficer),
                new(Permission.HrEmployee.ViewAll, "عرض كل الموظفين", "View all employees", HrManager, HrSpecialist, PayrollOfficer),
                new(Permission.HrEmployee.Add, "إضافة موظف", "Add employees", HrManager, HrSpecialist),
                new(Permission.HrEmployee.Edit, "تعديل بيانات الموظف", "Edit employee data", HrManager, HrSpecialist),
                new(Permission.HrEmployee.Delete, "حذف ملف موظف مسودة", "Delete draft employee files", HrManager),
                new(Permission.HrEmployee.ViewSensitive, "عرض الهوية والجواز والبيانات البنكية", "View identity, passport, and bank data", HrManager),
                new(Permission.HrEmployee.JobChange, "التغييرات الوظيفية", "Job changes", HrManager),
                new(Permission.HrEmployee.Import, "الاستيراد الجماعي للموظفين", "Bulk import of employees", HrManager)),

            new("Records", "العقود والوثائق والخطابات", "Contracts, documents, and letters",
                new(Permission.HrContract.List, "عرض العقود", "View contracts", HrManager, HrSpecialist),
                new(Permission.HrContract.Manage, "إدارة العقود", "Manage contracts", HrManager),
                new(Permission.HrDocument.List, "عرض الوثائق", "View documents", HrManager, HrSpecialist),
                new(Permission.HrDocument.Manage, "إدارة الوثائق", "Manage documents", HrManager, HrSpecialist),
                new(Permission.HrLetter.Issue, "إصدار الخطابات", "Issue letters", HrManager, HrSpecialist)),

            new("Lifecycle", "العهد والتهيئة وإنهاء الخدمة", "Assets, onboarding, and offboarding",
                new(Permission.HrAsset.Manage, "إدارة العهد", "Manage assets", HrManager, HrSpecialist),
                new(Permission.HrOnboarding.Manage, "إدارة التهيئة", "Manage onboarding", HrManager, HrSpecialist),
                new(Permission.HrOffboarding.Manage, "إدارة إنهاء الخدمة", "Manage offboarding", HrManager)),

            new("Requests", "الطلبات والموافقات", "Requests and approvals",
                new(Permission.HrRequest.ViewAll, "عرض كل الطلبات", "View all requests", HrManager, HrSpecialist),
                new(Permission.HrRequest.SubmitOnBehalf, "تقديم طلب نيابة عن موظف", "Submit requests for another employee", HrManager),
                new(Permission.HrRequestType.Manage, "إدارة أنواع الطلبات", "Manage request types", HrManager),
                new(Permission.HrWorkflow.Manage, "إدارة مسارات الموافقات", "Manage approval workflows", HrManager)),

            new("Leave", "الإجازات", "Leave",
                new(Permission.HrLeave.ViewAll, "عرض كل الإجازات", "View all leave", HrManager, HrSpecialist),
                new(Permission.HrLeave.Manage, "إدارة إجازات الموظفين وإلغاؤها", "Manage leave for employees and cancellations", HrManager, HrSpecialist),
                new(Permission.HrLeave.AdjustBalance, "تعديل أرصدة الإجازات", "Adjust leave balances", HrManager),
                new(Permission.HrLeaveType.Manage, "إدارة أنواع الإجازات", "Manage leave types", HrManager),
                new(Permission.HrHoliday.Manage, "إدارة العطلات وتقويم العمل", "Manage holidays and the work calendar", HrManager)),

            new("Attendance", "الحضور والورديات", "Attendance and shifts",
                new(Permission.HrAttendance.ViewAll, "عرض كل الحضور", "View all attendance", HrManager, HrSpecialist),
                new(Permission.HrAttendance.Manage, "استيراد ومعالجة الحضور", "Import and process attendance", HrManager),
                new(Permission.HrAttendance.Correct, "تصحيح الحضور مباشرة", "Correct attendance directly", HrManager, HrSpecialist),
                new(Permission.HrShift.Manage, "إدارة الورديات", "Manage shifts", HrManager)),

            new("Timesheets", "سجلات الوقت", "Timesheets",
                new(Permission.HrTimesheet.ViewAll, "عرض كل سجلات الوقت", "View all timesheets", HrManager, HrSpecialist),
                new(Permission.HrTimesheet.Approve, "اعتماد سجلات الوقت بدلًا من المدير المباشر", "Approve timesheets beyond the line manager", HrManager)),

            new("Payroll", "الرواتب", "Payroll",
                new(Permission.HrPayComponent.Manage, "إدارة مكونات الراتب", "Manage pay components", PayrollOfficer),
                new(Permission.HrPackage.View, "عرض حزم الرواتب", "View salary packages", PayrollOfficer, FinanceApprover),
                new(Permission.HrPackage.Manage, "إدارة حزم الرواتب", "Manage salary packages", PayrollOfficer),
                new(Permission.HrCostRate.View, "عرض تكلفة الساعة", "View hourly cost rates", PayrollOfficer, FinanceApprover),
                new(Permission.HrCostRate.Manage, "إدارة تكلفة الساعة", "Manage hourly cost rates", PayrollOfficer),
                new(Permission.HrLoan.Manage, "إدارة القروض والسلف", "Manage loans and advances", PayrollOfficer),
                new(Permission.HrPayroll.View, "عرض مسيرات الرواتب", "View payroll runs", PayrollOfficer, FinanceApprover),
                new(Permission.HrPayroll.Prepare, "إعداد مسير الرواتب", "Prepare payroll runs", PayrollOfficer),
                new(Permission.HrPayroll.Approve, "اعتماد مسير الرواتب", "Approve payroll runs", FinanceApprover),
                new(Permission.HrPayroll.Publish, "نشر مسير الرواتب", "Publish payroll runs", PayrollOfficer),
                new(Permission.HrPayroll.Export, "تصدير ملف البنك والقيد المحاسبي", "Export the bank file and journal", PayrollOfficer)),

            new("Performance", "الأداء", "Performance",
                new(Permission.HrAppraisal.Manage, "إدارة دورات ونماذج التقييم", "Manage appraisal cycles and templates", HrManager),
                new(Permission.HrAppraisal.Calibrate, "مواءمة التقييمات", "Calibrate appraisals", HrManager)),

            new("Recruitment", "التوظيف", "Recruitment",
                new PermissionEntry(Permission.HrRecruitment.Manage, "إدارة التوظيف", "Manage recruitment", HrManager)),

            new("Reports", "التقارير والاستعلامات الذكية", "Reports and smart inquiries",
                new(Permission.HrReports.View, "عرض التقارير", "View reports", HrManager, HrSpecialist, PayrollOfficer, FinanceApprover),
                new(Permission.HrReports.Payroll, "تقارير الرواتب", "Payroll reports", PayrollOfficer, FinanceApprover),
                new(Permission.HrAi.Use, "الاستعلامات الذكية", "Smart inquiries")),
        ];
    }
}
