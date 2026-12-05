using Identity.Core.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.PostgreSql.Repositories.Users;

/// <summary><see cref="IUserAccountRepository"/> over EF Core and PostgreSQL.</summary>
public sealed class UserAccountRepository(AuthenticationDbContext authenticationDbContext)
    : Repository<UserAccount>(authenticationDbContext), IUserAccountRepository
{
    /// <inheritdoc />
    protected override string DuplicateMessage => "A user with this email already exists.";

    /// <inheritdoc />
    protected override string ConcurrentChangeMessage => "The account changed at the same time. Try again.";

    /// <inheritdoc />
    public Task<UserAccount?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = UserAccount.NormalizeEmail(email);

        return AuthenticationDbContext.UserAccounts
            .FirstOrDefaultAsync(account => account.NormalizedEmail == normalizedEmail, cancellationToken);
    }
}
