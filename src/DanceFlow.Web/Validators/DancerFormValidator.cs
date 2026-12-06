using DanceFlow.Web.ViewModels;
using FluentValidation;

namespace DanceFlow.Web.Validators;

public class DancerFormValidator : AbstractValidator<DancerFormModel>
{
    public DancerFormValidator()
    {
        RuleFor(form => form.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Вкажіть ім'я танцюриста.")
            .MaxTrimmedLength(100)
            .WithMessage("Ім'я має містити не більше 100 символів.");

        RuleFor(form => form.Age)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("Вкажіть вік танцюриста.")
            .InclusiveBetween(3, 110)
            .WithMessage("Вік має бути від 3 до 110 років.");

        RuleFor(form => form.ClubId).NotNull().WithMessage("Оберіть клуб.");
    }
}
