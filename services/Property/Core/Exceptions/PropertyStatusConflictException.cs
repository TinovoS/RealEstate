using Property.Core.Enums;

namespace Property.Core.Exceptions;

/// <summary>The action is not allowed in the property's current status (409).</summary>
public sealed class PropertyStatusConflictException(string action, PropertyStatus currentStatus)
    : Exception($"Cannot {action} while the property is {currentStatus}.")
{
    /// <summary>The status the property was in.</summary>
    public PropertyStatus CurrentStatus { get; } = currentStatus;
}
