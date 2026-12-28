namespace Sales.Core.Exceptions;

/// <summary>Resource not found.</summary>
public sealed class NotFoundException(string message) : Exception(message);
