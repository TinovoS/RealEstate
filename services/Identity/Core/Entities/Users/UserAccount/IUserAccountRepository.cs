namespace Identity.Core.Entities.Users;

/// <summary>User account storage.</summary>
public interface IUserAccountRepository : IRepository<UserAccount>
{
    /// <summary>Returns null when no account uses the email. Upper and lower case do not matter.</summary>
    Task<UserAccount?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
