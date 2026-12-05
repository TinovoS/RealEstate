namespace Identity.Core.Exceptions;

/// <summary>Conflicts with existing data (409).</summary>
public sealed class ConflictException(string message) : Exception(message);
