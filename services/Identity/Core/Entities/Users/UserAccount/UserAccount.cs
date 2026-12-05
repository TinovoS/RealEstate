using Identity.Core.Enums.Users;

namespace Identity.Core.Entities.Users;

/// <summary>User account with its sign-in data. It changes only through its methods.</summary>
public sealed class UserAccount
{
    /// <summary>Wrong passwords in a row that lock the account.</summary>
    public const int MaxFailedLogins = 5;

    /// <summary>How long a locked account stays locked.</summary>
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    /// <summary>Creates an account without a password hash.</summary>
    public UserAccount(string id, string email, string firstName, string lastName, UserRole role, DateTime createdAt)
    {
        Id = id;
        Email = email;
        NormalizedEmail = NormalizeEmail(email);
        FirstName = firstName;
        LastName = lastName;
        Role = role;
        CreatedAt = createdAt;
    }

    /// <summary>Account id. It does not change.</summary>
    public string Id { get; private set; }

    /// <summary>Email address.</summary>
    public string Email { get; private set; }

    /// <summary>Email in upper case, for a unique lookup that ignores case.</summary>
    public string NormalizedEmail { get; private set; }

    /// <summary>Password hash, never the password itself.</summary>
    public string PasswordHash { get; private set; } = string.Empty;

    /// <summary>First name.</summary>
    public string FirstName { get; private set; }

    /// <summary>Last name.</summary>
    public string LastName { get; private set; }

    /// <summary>The single role of the user.</summary>
    public UserRole Role { get; private set; }

    /// <summary>Creation time (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Wrong passwords since the last successful sign-in or lockout.</summary>
    public int FailedLoginCount { get; private set; }

    /// <summary>End of the current lockout (UTC), or null.</summary>
    public DateTime? LockoutEnd { get; private set; }

    /// <summary>Email form for the unique lookup.</summary>
    public static string NormalizeEmail(string email)
    {
        return email.ToUpperInvariant();
    }

    /// <summary>Returns true while a lockout is active.</summary>
    public bool IsLockedOut(DateTime now)
    {
        return LockoutEnd > now;
    }

    /// <summary>Counts a wrong password and locks the account at the limit.</summary>
    public void RecordFailedLogin(DateTime now)
    {
        FailedLoginCount++;

        if (FailedLoginCount < MaxFailedLogins)
        {
            return;
        }

        LockoutEnd = now + LockoutDuration;
        FailedLoginCount = 0;
    }

    /// <summary>Clears wrong passwords and the lockout. Returns true when something changed.</summary>
    public bool RecordSuccessfulLogin()
    {
        if (FailedLoginCount == 0 && LockoutEnd is null)
        {
            return false;
        }

        FailedLoginCount = 0;
        LockoutEnd = null;

        return true;
    }

    /// <summary>Changes the given names; a null name stays unchanged.</summary>
    public void UpdateProfile(string? firstName, string? lastName)
    {
        FirstName = firstName ?? FirstName;
        LastName = lastName ?? LastName;
    }

    /// <summary>Replaces the password hash.</summary>
    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
    }
}
