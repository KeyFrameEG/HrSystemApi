using API.Services.Files;
using BLL.ViewModels.Files;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Files
{
    /// <summary>A name that does not exist is not an error: its URL comes back null, like a file the user may not open.</summary>
    public class SignUrlsVMValidator : AbstractValidator<SignUrlsVM>
    {
        private const int MaxNameLength = 100;

        public SignUrlsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Names).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Names.Count).LessThanOrEqualTo(PrivateFiles.MaxNamesPerCall).OverridePropertyName(nameof(SignUrlsVM.Names))
                .WithMessage(_ => localizer["TooManyFileNames", PrivateFiles.MaxNamesPerCall])
                .When(x => x.Names != null);
            RuleForEach(x => x.Names).NotEmpty().MaximumLength(MaxNameLength).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }
}
