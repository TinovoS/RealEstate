namespace Identity.Core.Exceptions;

/// <summary>Resource not found (404).</summary>
public sealed class NotFoundException(string message) : Exception(message);
