using Identity.Api.Utilities.Users;

namespace Identity.Api.Models.Users;

/// <summary>Profile update body. A missing or null field stays unchanged.</summary>
public sealed class UserProfileUpdateRequest
{
    /// <summary>New first name.</summary>
    [UserPersonName]
    public string? FirstName { get; set; }

    /// <summary>New last name.</summary>
    [UserPersonName]
    public string? LastName { get; set; }
}
