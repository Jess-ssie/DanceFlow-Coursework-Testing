namespace DanceFlow.Web.Services;

public record OperationError(string Field, string Message);

public class OperationResult
{
    public bool Succeeded => !IsNotFound && Errors.Count == 0;
    public bool IsNotFound { get; private init; }
    public IReadOnlyList<OperationError> Errors { get; private init; } = [];

    public static OperationResult Success() => new();

    public static OperationResult NotFound() => new() { IsNotFound = true };

    public static OperationResult Fail(string field, string message) =>
        new() { Errors = [new OperationError(field, message)] };

    public static OperationResult Fail(IEnumerable<OperationError> errors) =>
        new() { Errors = errors.ToList() };
}
