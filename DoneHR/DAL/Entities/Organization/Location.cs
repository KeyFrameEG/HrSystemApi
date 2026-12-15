namespace DAL.Entities.Organization
{
    /// <summary>
    /// A branch of a company. Its country decides the rules of the employees who work there (leave,
    /// holidays, weekly off days, payroll, bank file), so the company and the country never change after
    /// it is added: a branch added under the wrong one is deactivated and added again. Web check-in
    /// compares the phone's GPS with the coordinates and the radius. Each name is unique inside the
    /// company; a branch is deactivated, never deleted.
    /// </summary>
    public class Location : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        /// <summary>A supported country code (Countries).</summary>
        public string Country { get; set; } = string.Empty;

        public string? NameAr { get; set; }
        public string? NameEn { get; set; }

        /// <summary>The short label of the branch in the org chart and the companies lists, such as "القاهرة".</summary>
        public string City { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }

        /// <summary>In whole meters.</summary>
        public int AttendanceRadius { get; set; }

        /// <summary>An IANA id, such as Africa/Cairo; attendance punches are read in it.</summary>
        public string TimeZone { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}
