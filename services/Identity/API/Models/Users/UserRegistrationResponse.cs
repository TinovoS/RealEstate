using Identity.Core.Entities.Users;

namespace Identity.Api.Models.Users;

/// <summary>Registration result.</summary>
public sealed class UserRegistrationResponse
{
    /// <summary>Account id.</summary>
    public required string Id { get; init; }

    /// <summary>Email address.</summary>
    public required string Email { get; init; }

    /// <summary>First name.</summary>
    public required string FirstName { get; init; }

    /// <summary>Last name.</summary>
    public required string LastName { get; init; }

    /// <summary>Role name.</summary>
    public required string Role { get; init; }

    /// <summary>Creates the response from an account.</summary>
    public static UserRegistrationResponse FromUserAccount(UserAccount userAccount)
    {
        return new UserRegistrationResponse
        {
            Id = userAccount.Id,
            Email = userAccount.Email,
            FirstName = userAccount.FirstName,
            LastName = userAccount.LastName,
            Role = userAccount.Role.ToString(),
        };
    }
}
