using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Models.Users;

/// <summary>Password change body.</summary>
public sealed class UserPasswordChangeRequest
{
    /// <summary>Current password.</summary>
    [MinLength(1)]
    public required string CurrentPassword { get; set; }

    /// <summary>New password. The Identity password rules check it.</summary>
    [MinLength(1)]
    public required string NewPassword { get; set; }
}
