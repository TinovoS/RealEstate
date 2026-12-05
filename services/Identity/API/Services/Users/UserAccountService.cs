using Identity.Api.Models.Users;
using Identity.Core.Entities.Users;
using Identity.Core.Enums.Users;
using Identity.Core.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace Identity.Api.Services.Users;

/// <summary>User account rules: passwords, sign-in, lockout and profile changes.</summary>
public sealed partial class UserAccountService(
    IUserAccountRepository userAccountRepository,
    IPasswordHasher<UserAccount> passwordHasher,
    UserAccessTokenService userAccessTokenService,
    TimeProvider timeProvider,
    ILogger<UserAccountService> logger)
{
    private const int MinPasswordLength = 8;
    private const string UserNotFoundMessage = "User does not exist.";
    private const string InvalidCredentialsMessage = "Wrong email or password.";
    private const string LockedOutMessage = "Too many wrong passwords. Try again in a few minutes.";

    /// <summary>Creates the account with its role.</summary>
    public async Task<UserAccount> RegisterAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        ThrowIfWeakPassword(password);

        var userAccount = new UserAccount(
            Guid.NewGuid().ToString(),
            email,
            firstName,
            lastName,
            role,
            timeProvider.GetUtcNow().UtcDateTime);

        userAccount.SetPasswordHash(passwordHasher.HashPassword(userAccount, password));

        await userAccountRepository.AddAsync(userAccount, cancellationToken);

        LogUserRegistered(logger, userAccount.Id, userAccount.Role);

        return userAccount;
    }

    /// <summary>Checks the credentials and issues an access token. A locked account gets the same error.</summary>
    public async Task<UserLoginResponse> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var userAccount = await userAccountRepository.GetByEmailAsync(email, cancellationToken);

        if (userAccount is null
            || userAccount.IsLockedOut(now)
            || !await VerifyPasswordAsync(userAccount, password, now, cancellationToken))
        {
            throw new InvalidCredentialsException(InvalidCredentialsMessage);
        }

        var accessToken = userAccessTokenService.CreateAccessToken(userAccount);

        LogUserLoggedIn(logger, userAccount.Id);

        return accessToken;
    }

    /// <summary>Gets an account by id.</summary>
    public async Task<UserAccount> GetUserAccountAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await userAccountRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException(UserNotFoundMessage);
    }

    /// <summary>Updates the given profile fields; a null field stays unchanged.</summary>
    public async Task<UserAccount> UpdateProfileAsync(
        string userId,
        string? firstName = null,
        string? lastName = null,
        CancellationToken cancellationToken = default)
    {
        var userAccount = await GetUserAccountAsync(userId, cancellationToken);

        userAccount.UpdateProfile(firstName, lastName);
        await userAccountRepository.UpdateAsync(userAccount, cancellationToken);

        LogUserProfileUpdated(logger, userAccount.Id);

        return userAccount;
    }

    /// <summary>Changes the password after it checks the current one.</summary>
    public async Task ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var userAccount = await GetUserAccountAsync(userId, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (userAccount.IsLockedOut(now))
        {
            throw new BusinessRuleViolationException(
                new Dictionary<string, string[]> { ["LockedOut"] = [LockedOutMessage] });
        }

        if (passwordHasher.VerifyHashedPassword(userAccount, userAccount.PasswordHash, currentPassword)
            == PasswordVerificationResult.Failed)
        {
            userAccount.RecordFailedLogin(now);
            await SaveSignInStateAsync(userAccount, cancellationToken);

            throw new BusinessRuleViolationException(
                new Dictionary<string, string[]> { ["PasswordMismatch"] = ["Incorrect password."] });
        }

        ThrowIfWeakPassword(newPassword);

        userAccount.RecordSuccessfulLogin();
        userAccount.SetPasswordHash(passwordHasher.HashPassword(userAccount, newPassword));
        await userAccountRepository.UpdateAsync(userAccount, cancellationToken);

        LogUserPasswordChanged(logger, userAccount.Id);
    }

    /// <summary>Checks a password, counts a wrong one and clears the count after a right one.</summary>
    private async Task<bool> VerifyPasswordAsync(
        UserAccount userAccount,
        string password,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var result = passwordHasher.VerifyHashedPassword(userAccount, userAccount.PasswordHash, password);

        if (result == PasswordVerificationResult.Failed)
        {
            userAccount.RecordFailedLogin(now);
            await SaveSignInStateAsync(userAccount, cancellationToken);

            return false;
        }

        var changed = userAccount.RecordSuccessfulLogin();

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            userAccount.SetPasswordHash(passwordHasher.HashPassword(userAccount, password));
            changed = true;
        }

        if (changed)
        {
            await SaveSignInStateAsync(userAccount, cancellationToken);
        }

        return true;
    }

    /// <summary>Saves the wrong-password count and lockout. A change at the same time wins, so a conflict is ignored.</summary>
    private async Task SaveSignInStateAsync(UserAccount userAccount, CancellationToken cancellationToken)
    {
        try
        {
            await userAccountRepository.UpdateAsync(userAccount, cancellationToken);
        }
        catch (ConflictException)
        {
        }
    }

    /// <summary>Throws with the error codes of ASP.NET Core Identity when the password breaks a rule.</summary>
    private static void ThrowIfWeakPassword(string password)
    {
        var errors = new Dictionary<string, string[]>();

        if (password.Length < MinPasswordLength)
        {
            errors["PasswordTooShort"] = [$"Passwords must be at least {MinPasswordLength} characters."];
        }

        if (!password.Any(char.IsAsciiDigit))
        {
            errors["PasswordRequiresDigit"] = ["Passwords must have at least one digit ('0'-'9')."];
        }

        if (!password.Any(char.IsAsciiLetterLower))
        {
            errors["PasswordRequiresLower"] = ["Passwords must have at least one lowercase ('a'-'z')."];
        }

        if (!password.Any(char.IsAsciiLetterUpper))
        {
            errors["PasswordRequiresUpper"] = ["Passwords must have at least one uppercase ('A'-'Z')."];
        }

        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }
    }

    [LoggerMessage(LogLevel.Information, "User {UserId} registered as {Role}")]
    private static partial void LogUserRegistered(ILogger logger, string userId, UserRole role);

    [LoggerMessage(LogLevel.Information, "User {UserId} logged in")]
    private static partial void LogUserLoggedIn(ILogger logger, string userId);

    [LoggerMessage(LogLevel.Information, "User {UserId} updated their profile")]
    private static partial void LogUserProfileUpdated(ILogger logger, string userId);

    [LoggerMessage(LogLevel.Information, "User {UserId} changed their password")]
    private static partial void LogUserPasswordChanged(ILogger logger, string userId);
}
