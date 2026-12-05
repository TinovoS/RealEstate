namespace Identity.Core.Exceptions;

/// <summary>Wrong email or password (401).</summary>
public sealed class InvalidCredentialsException(string message) : Exception(message);
