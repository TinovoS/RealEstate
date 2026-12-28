namespace Sales.Core.Exceptions;

/// <summary>Conflicts with existing data.</summary>
public sealed class ConflictException(string message) : Exception(message);
