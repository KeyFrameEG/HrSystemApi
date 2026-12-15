namespace DAL.Entities.Employees
{
    /// <summary>The service status of an employee: one at a time, with its history (EmployeeStatusHistory).</summary>
    public enum ServiceStatus
    {
        Candidate,
        Onboarding,
        Probation,
        Active,
        Suspended,
        Resigned,
        Terminated,
    }

    public static class ServiceStatuses
    {
        /// <summary>The statuses counted as employees in service: they hold their position and branch.</summary>
        public static readonly ServiceStatus[] InService =
            [ServiceStatus.Onboarding, ServiceStatus.Probation, ServiceStatus.Active, ServiceStatus.Suspended];
    }

    /// <summary>Why a job record starts.</summary>
    public enum JobChangeType
    {
        Hire,
        Transfer,
        Promotion,
        PayChange,
        Rehire,
        Suspend,
        Resume,
    }
}
