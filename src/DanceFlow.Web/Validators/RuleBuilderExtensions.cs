using FluentValidation;

namespace DanceFlow.Web.Validators;

public static class RuleBuilderExtensions
{
    public static IRuleBuilderOptions<T, string?> MaxTrimmedLength<T>(
        this IRuleBuilder<T, string?> rule,
        int maxLength
    ) => rule.Must(value => value is null || value.Trim().Length <= maxLength);
}
