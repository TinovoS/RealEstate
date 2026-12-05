# Identity Service

Registration, login and JWT access tokens. Roles: Seller, Broker, Buyer. Broker profiles.

Database: `auth_db`

## Structure

| Folder | Project | Contents |
|---|---|---|
| `API/` | `Identity.Api` | Controllers, services with business rules (password rules, hashing, lockout), JWT access tokens, requests and responses, Scalar. |
| `Core/` | `Identity.Core` | The `UserAccount` entity with its rules (lockout, profile changes) and its repository interface, `IRepository`, roles and exceptions. No NuGet packages. |
| `Infrastructure/` | `Identity.Infrastructure` | PostgreSQL: the `UserAccounts` table, migrations and `UserAccountRepository` over EF Core. |

## First start

1. Apply the migrations. They create the `UserAccounts` table, and they move accounts from the old ASP.NET Core Identity tables.
2. Start the service from the `API/` folder with `dotnet run`.

## Scalar

In the Development environment, the Scalar API documentation is at `/api`. Paste the token from the `POST /auth/login` response (`accessToken` field) into the Bearer field, without the `Bearer` prefix. Scalar keeps it after a page refresh.
