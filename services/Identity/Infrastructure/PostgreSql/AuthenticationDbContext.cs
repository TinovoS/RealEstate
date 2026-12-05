using Identity.Core.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.PostgreSql;

/// <summary><c>auth_db</c> context.</summary>
public sealed class AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options) : DbContext(options)
{
    /// <summary>User accounts.</summary>
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var userAccount = modelBuilder.Entity<UserAccount>();

        userAccount.HasKey(account => account.Id);
        userAccount.Property(account => account.Email).HasMaxLength(256);
        userAccount.Property(account => account.NormalizedEmail).HasMaxLength(256);
        userAccount.HasIndex(account => account.NormalizedEmail).IsUnique();
        userAccount.Property(account => account.FirstName).HasMaxLength(100);
        userAccount.Property(account => account.LastName).HasMaxLength(100);
        userAccount.Property(account => account.Role).HasConversion<string>().HasMaxLength(20);
        userAccount.Property<uint>("Version").IsRowVersion();
    }
}
