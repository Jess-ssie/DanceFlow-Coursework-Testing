using DanceFlow.Web.ViewModels;
using FluentValidation;

namespace DanceFlow.Web.Validators;

public class ClubFormValidator : AbstractValidator<ClubFormModel>
{
    public ClubFormValidator()
    {
        RuleFor(form => form.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Вкажіть назву клубу.")
            .MaxTrimmedLength(100)
            .WithMessage("Назва клубу має містити не більше 100 символів.");

        RuleFor(form => form.City)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Вкажіть місто клубу.")
            .MaxTrimmedLength(100)
            .WithMessage("Назва міста має містити не більше 100 символів.");
    }
}
