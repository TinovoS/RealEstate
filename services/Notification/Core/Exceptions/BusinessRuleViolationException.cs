namespace Notification.Core.Exceptions;

/// <summary>Business rule violation (400).</summary>
public sealed class BusinessRuleViolationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more business rules were violated.")
{
    /// <summary>Errors by field.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
