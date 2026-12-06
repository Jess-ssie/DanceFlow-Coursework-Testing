using DanceFlow.Web.ViewModels;
using FluentValidation;

namespace DanceFlow.Web.Validators;

public class CompetitionFormValidator : AbstractValidator<CompetitionFormModel>
{
    public CompetitionFormValidator()
    {
        RuleFor(form => form.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Вкажіть назву змагання.")
            .MaxTrimmedLength(100)
            .WithMessage("Назва змагання має містити не більше 100 символів.");

        RuleFor(form => form.Date)
            .Must(date => date.HasValue && date.Value != default)
            .WithMessage("Вкажіть коректну дату проведення змагання.");

        RuleFor(form => form.Location)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Вкажіть місце проведення змагання.")
            .MaxTrimmedLength(100)
            .WithMessage("Місце проведення має містити не більше 100 символів.");

        RuleFor(form => form.MaxParticipants)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("Вкажіть максимальну кількість учасників.")
            .InclusiveBetween(1, 500)
            .WithMessage("Кількість учасників має бути від 1 до 500.");
    }
}
