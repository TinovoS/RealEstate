using System.ComponentModel.DataAnnotations;
using Identity.Api.Utilities.Users;

namespace Identity.Api.Models.Users;

/// <summary>Registration body.</summary>
public sealed class UserRegistrationRequest
{
    /// <summary>Email address.</summary>
    [EmailAddress]
    [MaxLength(256)]
    public required string Email { get; set; }

    /// <summary>Password. The Identity password rules check it.</summary>
    [MinLength(1)]
    public required string Password { get; set; }

    /// <summary>First name.</summary>
    [UserPersonName]
    public required string FirstName { get; set; }

    /// <summary>Last name.</summary>
    [UserPersonName]
    public required string LastName { get; set; }

    /// <summary>Exact <see cref="Core.Enums.Users.UserRole"/> name.</summary>
    public required string Role { get; set; }
}
