namespace Helper.Lookups
{
    /// <summary>SystemKey of every lookup category. Code finds a category by this key, never by its name.</summary>
    public static class LookupCategoryKeys
    {
        public const string Nationality = "Nationality";
        public const string Gender = "Gender";
        public const string MaritalStatus = "MaritalStatus";
        public const string Religion = "Religion";
        public const string Bank = "Bank";
        public const string DocumentType = "DocumentType";
        public const string EducationLevel = "EducationLevel";
        public const string Relationship = "Relationship";
        public const string AssetType = "AssetType";
        public const string TerminationReason = "TerminationReason";
        public const string ContractType = "ContractType";
        public const string EmploymentType = "EmploymentType";
        public const string HrRequestCategory = "HrRequestCategory";
    }

    /// <summary>
    /// SystemKey ("{Category}.{Value}") of the system values: the values a business rule depends on. They
    /// cannot be deactivated and their key never changes. Code finds a value by this key, never by its name.
    /// </summary>
    public static class LookupKeys
    {
        public static class Nationality
        {
            public const string Egyptian = "Nationality.Egyptian";
            public const string Saudi = "Nationality.Saudi";
        }

        public static class Gender
        {
            public const string Male = "Gender.Male";
            public const string Female = "Gender.Female";
        }

        public static class MaritalStatus
        {
            public const string Single = "MaritalStatus.Single";
            public const string Married = "MaritalStatus.Married";
            public const string Divorced = "MaritalStatus.Divorced";
            public const string Widowed = "MaritalStatus.Widowed";
        }

        public static class Religion
        {
            public const string Muslim = "Religion.Muslim";
            public const string Christian = "Religion.Christian";
        }

        /// <summary>Identity documents: their number is encrypted and follows the identity number rules.</summary>
        public static class DocumentType
        {
            public const string NationalId = "DocumentType.NationalId";
            public const string Passport = "DocumentType.Passport";
            public const string ResidencePermit = "DocumentType.ResidencePermit";
            public const string WorkPermit = "DocumentType.WorkPermit";
            public const string Letter = "DocumentType.Letter";
        }

        public static class Relationship
        {
            public const string Father = "Relationship.Father";
            public const string Mother = "Relationship.Mother";
            public const string Spouse = "Relationship.Spouse";
            public const string Son = "Relationship.Son";
            public const string Daughter = "Relationship.Daughter";
            public const string Brother = "Relationship.Brother";
            public const string Sister = "Relationship.Sister";
        }

        /// <summary>The end-of-service formula depends on the reason.</summary>
        public static class TerminationReason
        {
            public const string Resignation = "TerminationReason.Resignation";
            public const string ContractEnd = "TerminationReason.ContractEnd";
            public const string EmployerTermination = "TerminationReason.EmployerTermination";
            public const string DisciplinaryDismissal = "TerminationReason.DisciplinaryDismissal";
            public const string ProbationTermination = "TerminationReason.ProbationTermination";
            public const string Retirement = "TerminationReason.Retirement";
            public const string Death = "TerminationReason.Death";
        }

        public static class ContractType
        {
            public const string FixedTerm = "ContractType.FixedTerm";
            public const string Indefinite = "ContractType.Indefinite";
        }

        public static class EmploymentType
        {
            public const string FullTime = "EmploymentType.FullTime";
            public const string PartTime = "EmploymentType.PartTime";
            public const string Contractor = "EmploymentType.Contractor";
        }

        /// <summary>Each category has its own request fields and execution step.</summary>
        public static class HrRequestCategory
        {
            public const string SalaryCertificate = "HrRequestCategory.SalaryCertificate";
            public const string ExperienceCertificate = "HrRequestCategory.ExperienceCertificate";
            public const string DataChange = "HrRequestCategory.DataChange";
            public const string LoanOrAdvance = "HrRequestCategory.LoanOrAdvance";
            public const string BusinessTrip = "HrRequestCategory.BusinessTrip";
            public const string ExpenseClaim = "HrRequestCategory.ExpenseClaim";
            public const string Resignation = "HrRequestCategory.Resignation";
        }
    }
}
