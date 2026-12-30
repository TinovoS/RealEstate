namespace Brokerage.Core.Exceptions;

/// <summary>The data breaks one or more rules (400, errors by field).</summary>
public sealed class BusinessRuleViolationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more business rules were violated.")
{
    /// <summary>Errors by field.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
