using Identity.Core.Entities.Users;

namespace Identity.Api.Models.Users;

/// <summary>User profile, without email.</summary>
public sealed class UserProfileResponse
{
    /// <summary>Account id.</summary>
    public required string Id { get; init; }

    /// <summary>First name.</summary>
    public required string FirstName { get; init; }

    /// <summary>Last name.</summary>
    public required string LastName { get; init; }

    /// <summary>Role name.</summary>
    public required string Role { get; init; }

    /// <summary>Creates the response from an account.</summary>
    public static UserProfileResponse FromUserAccount(UserAccount userAccount)
    {
        return new UserProfileResponse
        {
            Id = userAccount.Id,
            FirstName = userAccount.FirstName,
            LastName = userAccount.LastName,
            Role = userAccount.Role.ToString(),
        };
    }
}
