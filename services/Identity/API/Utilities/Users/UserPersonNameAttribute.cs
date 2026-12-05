using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Utilities.Users;

/// <summary>Non-blank first or last name of up to 100 characters.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class UserPersonNameAttribute : LengthAttribute
{
    /// <summary>Sets the length limits and the error message.</summary>
    public UserPersonNameAttribute()
        : base(1, 100)
    {
        ErrorMessage = "The {0} field must have {1} to {2} characters and must not be blank.";
    }

    /// <inheritdoc />
    public override bool IsValid(object? value)
    {
        return base.IsValid(value) && (value is not string text || !string.IsNullOrWhiteSpace(text));
    }
}
