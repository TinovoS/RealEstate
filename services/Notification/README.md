# Notification Service

Sends email to users. Locally all mail goes to Mailpit, a fake mail server that keeps every message in its inbox page instead of delivering it.

Port: 5005. No database.

## Structure

Clean Architecture: dependencies point inward, to Core.

| Folder | Project | Contents | Depends on |
|---|---|---|---|
| `Core/` | `Notification.Core` | The `EmailMessage` entity with its rules (one bare address, one line subject up to 200 characters, body up to 50,000), the `IEmailSender` interface and the exceptions. No NuGet packages. | nothing |
| `App/` | `Notification.App` | `INotificationService` + `NotificationService` and the `SendEmailRequest` DTO. | Core |
| `Infrastructure/` | `Notification.Infrastructure` | `Email/`: `SmtpEmailSender` (MailKit), `SmtpOptions`, `AddSmtpEmailServices`. | Core |
| `API/` | `Notification.Api` | `Program.cs`, `NotificationsController`, `/health`, the API key check in `Security/` (`ApiKeyOptions`, `ApiKeyMiddleware`), sample requests in `Notification.Api.http`. | App, Infrastructure (registration only) |
| `Tests/` | `Notification.Tests` | xUnit: entity rules, the service, the HTTP API in memory with a fake sender, and `SmtpEmailSender` against a tiny SMTP server in the test. No Mailpit needed. | API |

## Endpoints

| Method | Path | Answer |
|---|---|---|
| `GET` | `/health` | `200 Healthy` |
| `POST` | `/notifications/email` | Header `X-Api-Key`, body `{ "to", "subject", "body" }` (plain text). `204` sent; `400` ValidationProblem with errors per field; `401` key missing or wrong; `503` mail server unreachable or refused. |

The service is **internal**: the gateway has no route to it, so browsers cannot call it. Other services call it directly and must send the shared key in the `X-Api-Key` header; `/health` is open. Keep port 5005 inside the private network anyway. When the team picks how services send events (`shared/Contracts`), the service will also react to events, e.g. "user registered".

## Settings (`Smtp` section)

| Key | Default | Meaning |
|---|---|---|
| `Host` | `localhost` | Mail server. From the Dev Container: `host.docker.internal`; inside Docker Compose: `mailpit`. |
| `Port` | `1025` | Mailpit SMTP port. |
| `Security` | `None` | `None` (Mailpit only), `StartTls` or `SslOnConnect`. |
| `FromAddress` | `no-reply@realestate.local` | Sender address. Required; a wrong value stops the service at startup. |
| `FromName` | `RealEstate` | Sender name. |
| `TimeoutSeconds` | `10` | Time limit for one send. |

Override with environment variables, e.g. `Smtp__Host=host.docker.internal`.

## Settings (`ApiKey` section)

| Key | Default | Meaning |
|---|---|---|
| `Key` | none; `appsettings.Development.json` has a local key | The key callers send in `X-Api-Key`. At least 32 characters; without it the service does not start. Set it with `ApiKey__Key` (Docker Compose: `NOTIFICATION_API_KEY` in `docker/.env`). Never commit a real key. |

## Run locally

1. Start Mailpit: `docker compose up -d mailpit` in `docker/`.
2. In the Dev Container, from `services/Notification/API/`: `Smtp__Host=host.docker.internal dotnet run`.
3. Send a request from `Notification.Api.http` and open http://localhost:8025 to see the mail.

## Run in Docker Compose

`docker compose up -d notification` in `docker/` builds the image (`services/Notification/Dockerfile`, build context = repository root, filtered by `Dockerfile.dockerignore`) and starts `re-notification` together with Mailpit. Inside Compose it sends to `mailpit:1025`, and other Compose services call it at `http://notification:8080`. On the host it answers at http://localhost:5005, bound to `127.0.0.1` only (change the port with `NOTIFICATION_PORT` in `docker/.env`). Stop the Dev Container copy first if it also uses port 5005.
