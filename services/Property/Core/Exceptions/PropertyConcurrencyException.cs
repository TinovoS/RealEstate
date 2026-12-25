namespace Property.Core.Exceptions;

/// <summary>Someone else changed the property at the same time (409); load it again and retry.</summary>
public sealed class PropertyConcurrencyException(Exception innerException)
    : Exception("The property was changed by someone else in the meantime. Load it again and retry.", innerException);
