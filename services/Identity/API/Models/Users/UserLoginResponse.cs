namespace Identity.Api.Models.Users;

/// <summary>Login result: the access token and the signed-in user.</summary>
public sealed class UserLoginResponse
{
    /// <summary>JWT for the Authorization header.</summary>
    public required string AccessToken { get; init; }

    /// <summary>Token expiry (UTC).</summary>
    public required DateTime ExpiresAt { get; init; }

    /// <summary>Account id. Use it in <c>/users/{id}</c>.</summary>
    public required string UserId { get; init; }

    /// <summary>Email address.</summary>
    public required string Email { get; init; }

    /// <summary>First name.</summary>
    public required string FirstName { get; init; }

    /// <summary>Last name.</summary>
    public required string LastName { get; init; }

    /// <summary>Role name.</summary>
    public required string Role { get; init; }

    /// <summary>Account creation time (UTC).</summary>
    public required DateTime CreatedAt { get; init; }
}
