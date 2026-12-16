using API.Validations.Users;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Settings;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    public class EmployeeIdVMValidator : AbstractValidator<EmployeeIdVM>
    {
        public EmployeeIdVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetSectionVMValidator : AbstractValidator<GetSectionVM>
    {
        public GetSectionVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Section).Must(section => FileSections.All.Contains(section)).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class SetPhotoVMValidator : AbstractValidator<SetPhotoVM>
    {
        public SetPhotoVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Photo).NotNull().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    /// <summary>The asked section's data is required; its shape is checked here, the lookups and the numbers by the service.</summary>
    public class EditSectionVMValidator : AbstractValidator<EditSectionVM>
    {
        public EditSectionVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Section).Must(section => FileSections.All.Contains(section)).WithMessage(_ => localizer["InvalidFieldValue"]);

            When(x => x.Section == FileSections.Personal, () =>
                RuleFor(x => x.Personal).NotNull().WithMessage(_ => localizer["FieldRequired"]).SetValidator(new PersonalEditVMValidator(localizer)!));
            When(x => x.Section == FileSections.Identity, () =>
            {
                RuleFor(x => x.IdentityDocuments).NotNull().WithMessage(_ => localizer["FieldRequired"]);
                RuleForEach(x => x.IdentityDocuments).SetValidator(new IdentityDocumentEditVMValidator(localizer));
            });
            When(x => x.Section == FileSections.Contact, () =>
                RuleFor(x => x.Contact).NotNull().WithMessage(_ => localizer["FieldRequired"]).SetValidator(new ContactEditVMValidator(localizer)!));
            When(x => x.Section == FileSections.Dependents, () =>
            {
                RuleFor(x => x.Dependents).NotNull().WithMessage(_ => localizer["FieldRequired"]);
                RuleForEach(x => x.Dependents).SetValidator(new DependentEditVMValidator(localizer));
            });
            When(x => x.Section == FileSections.Education, () =>
                RuleFor(x => x.Education).NotNull().WithMessage(_ => localizer["FieldRequired"]).SetValidator(new EducationEditVMValidator(localizer)!));
            When(x => x.Section == FileSections.Bank, () =>
                RuleFor(x => x.Bank).NotNull().WithMessage(_ => localizer["FieldRequired"]).SetValidator(new BankAccountEditVMValidator(localizer)!));
        }
    }

    public class PersonalEditVMValidator : AbstractValidator<PersonalEditVM>
    {
        public PersonalEditVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.NameAr).PersonName(localizer);
            RuleFor(x => x.NameEn).PersonName(localizer);
            RuleFor(x => x.BirthDate).NotInFuture(localizer, "BirthDateNotFuture");
            foreach (var id in new System.Linq.Expressions.Expression<Func<PersonalEditVM, int?>>[]
                { x => x.GenderId, x => x.NationalityId, x => x.MaritalStatusId, x => x.ReligionId })
                RuleFor(id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class IdentityDocumentEditVMValidator : AbstractValidator<IdentityDocumentEditVM>
    {
        public IdentityDocumentEditVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.DocumentTypeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Number).MaximumLength(EmployeeLengths.DocumentNumber).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.IssueDate).NotInFuture(localizer, "IssueDateNotFuture");
            RuleFor(x => x.ExpiryDate).GreaterThan(x => x.IssueDate).When(x => x.IssueDate != null && x.ExpiryDate != null)
                .WithMessage(_ => localizer["ExpiryAfterIssue"]);
        }
    }

    public class ContactEditVMValidator : AbstractValidator<ContactEditVM>
    {
        public ContactEditVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.WorkPhone).MaximumLength(EmployeeLengths.Phone).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PersonalPhone).MaximumLength(EmployeeLengths.Phone).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Address).MaximumLength(EmployeeLengths.Address).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PersonalEmail!).UserEmail(localizer).When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));
            RuleFor(x => x.EmergencyContacts).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleForEach(x => x.EmergencyContacts).ChildRules(contact =>
            {
                contact.RuleFor(c => c.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
                contact.RuleFor(c => c.Name).PersonName(localizer);
                contact.RuleFor(c => c.RelationshipId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
                contact.RuleFor(c => c.Phone).NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                    .MaximumLength(EmployeeLengths.Phone).WithMessage(_ => localizer["InvalidFieldValue"]);
            });
        }
    }

    public class DependentEditVMValidator : AbstractValidator<DependentEditVM>
    {
        public DependentEditVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Name).PersonName(localizer);
            RuleFor(x => x.RelationshipId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.GenderId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.BirthDate).NotInFuture(localizer, "BirthDateNotFuture");
        }
    }

    public class EducationEditVMValidator : AbstractValidator<EducationEditVM>
    {
        public EducationEditVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Education).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Experience).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleForEach(x => x.Education).ChildRules(item =>
            {
                item.RuleFor(e => e.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
                item.RuleFor(e => e.EducationLevelId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
                item.RuleFor(e => e.Institution).NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                    .MaximumLength(EmployeeLengths.Institution).WithMessage(_ => localizer["InvalidFieldValue"]);
                item.RuleFor(e => e.Major).MaximumLength(EmployeeLengths.Institution).WithMessage(_ => localizer["InvalidFieldValue"]);
                item.RuleFor(e => e.EndDate).GreaterThan(e => e.StartDate).When(e => e.EndDate != null).WithMessage(_ => localizer["EndAfterStart"]);
            });
            RuleForEach(x => x.Experience).ChildRules(item =>
            {
                item.RuleFor(e => e.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
                item.RuleFor(e => e.CompanyName).NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                    .MaximumLength(EmployeeLengths.Institution).WithMessage(_ => localizer["InvalidFieldValue"]);
                item.RuleFor(e => e.JobTitle).PersonName(localizer);
                item.RuleFor(e => e.EndDate).GreaterThan(e => e.StartDate).When(e => e.EndDate != null).WithMessage(_ => localizer["EndAfterStart"]);
            });
        }
    }

    public class BankAccountEditVMValidator : AbstractValidator<BankAccountEditVM>
    {
        public BankAccountEditVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.BankId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.AccountHolderName).PersonName(localizer);
            RuleFor(x => x.Iban).Must(iban => Iban.IsValid(iban!)).When(x => !string.IsNullOrWhiteSpace(x.Iban)).WithMessage(_ => localizer["InvalidIban"]);
        }
    }

    internal static class FileFieldRules
    {
        public static IRuleBuilderOptions<T, DateOnly?> NotInFuture<T>(this IRuleBuilder<T, DateOnly?> rule, IStringLocalizer<SharedResource> localizer, string messageKey) =>
            rule.Must(date => date == null || date <= HrSettings.Today).WithMessage(_ => localizer[messageKey]);
    }

    /// <summary>An IBAN: two letters, two check digits, and up to 30 letters or digits, whose ISO 13616 check (mod 97) gives 1.</summary>
    internal static class Iban
    {
        private const int MinLength = 15;

        public static bool IsValid(string value)
        {
            var iban = value.Replace(" ", string.Empty).ToUpperInvariant();
            if (iban.Length < MinLength || iban.Length > EmployeeLengths.Iban || !iban.All(char.IsAsciiLetterOrDigit)
                || !char.IsAsciiLetter(iban[0]) || !char.IsAsciiLetter(iban[1]) || !char.IsAsciiDigit(iban[2]) || !char.IsAsciiDigit(iban[3]))
                return false;

            var remainder = 0;
            foreach (var c in iban[4..] + iban[..4])
            {
                var digits = char.IsAsciiDigit(c) ? c - '0' : c - 'A' + 10;
                remainder = digits < 10 ? (remainder * 10 + digits) % 97 : (remainder * 100 + digits) % 97;
            }
            return remainder == 1;
        }
    }
}
