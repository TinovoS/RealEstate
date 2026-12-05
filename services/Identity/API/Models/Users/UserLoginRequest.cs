using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Models.Users;

/// <summary>Login body.</summary>
public sealed class UserLoginRequest
{
    /// <summary>Email address.</summary>
    [EmailAddress]
    public required string Email { get; set; }

    /// <summary>Password.</summary>
    [MinLength(1)]
    public required string Password { get; set; }
}
