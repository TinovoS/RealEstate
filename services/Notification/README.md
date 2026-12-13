# Notification Service

Sends email to users, on request over HTTP and when other services publish events over RabbitMQ. Locally all mail goes to Mailpit, a fake mail server that keeps every message in its inbox page instead of delivering it.

Port: 5005. No database.

## Structure

Clean Architecture: dependencies point inward, to Core.

| Folder | Project | Contents | Depends on |
|---|---|---|---|
| `Core/` | `Notification.Core` | The `EmailMessage` entity with its rules (one bare address, one line subject up to 200 characters, body up to 50,000), the `IEmailSender` interface and the exceptions. No NuGet packages. | nothing |
| `App/` | `Notification.App` | `INotificationService` + `NotificationService`, the `SendEmailRequest` DTO, `IEventEmailService` + `EventEmailService`, and `Templates/` (`EventEmailTemplates`: recipients and text for each event; `FrontendLinks`). | Core, `shared/Contracts` |
| `Infrastructure/` | `Notification.Infrastructure` | `Email/`: `SmtpEmailSender` (MailKit), `SmtpOptions`, `AddSmtpEmailServices`. | Core |
| `API/` | `Notification.Api` | `Program.cs`, `NotificationsController`, `/health`, the API key check in `Security/` (`ApiKeyOptions`, `ApiKeyMiddleware`), `Consumers/EventEmailConsumer` (takes events from RabbitMQ), `Options/FrontendOptions`, sample requests in `Notification.Api.http`. | App, Infrastructure (registration only), `shared/Common` |
| `Tests/` | `Notification.Tests` | xUnit: entity rules, the service, the HTTP API in memory with a fake sender, and `SmtpEmailSender` against a tiny SMTP server in the test, the email templates, and the consumer on an in-memory bus. No Mailpit or RabbitMQ needed. | API |

## Endpoints

| Method | Path | Answer |
|---|---|---|
| `GET` | `/health` | `200 Healthy`; `200 Degraded` while RabbitMQ is unreachable (HTTP email still works). |
| `POST` | `/notifications/email` | Header `X-Api-Key`, body `{ "to", "subject", "body" }` (plain text). `204` sent; `400` ValidationProblem with errors per field; `401` key missing or wrong; `503` mail server unreachable or refused. |

The service is **internal**: the gateway has no route to it, so browsers cannot call it. Other services call it directly and must send the shared key in the `X-Api-Key` header; `/health` is open. Keep port 5005 inside the private network anyway.

## Events (RabbitMQ)

Notification listens on the queue `notification-event-email` for these events from `shared/Contracts` and sends one email per recipient:

| Event | Who gets an email | Content |
|---|---|---|
| `ContactExchanged` | broker and buyer | each gets the other's address and the property link |
| `BrokerContractSigned` | seller and broker | the agreed price and the property link |
| `AuctionClosed` | broker | how many offers came in and the property link |
| `SaleFollowUpDue` | broker and buyer | "did the sale go through?" after 7 days (`Attempt` 1) or 30 days (`Attempt` 2), with the sale link |
| `EmailVerificationRequested` | the user | the verification code |

Other events send no email. If sending fails, MassTransit tries again after 1, 5 and 15 seconds; then the message goes to the queue `notification-event-email_error`, where it can be checked and moved back in the RabbitMQ page (http://localhost:15672). The texts are in `App/Templates/EventEmailTemplates.cs`. Links point to frontend pages (`/properties/{id}`, `/sales/{id}`); change them there when the real pages get their paths.

## Settings (`RabbitMq` and `Frontend` sections)

| Key | Default | Meaning |
|---|---|---|
| `RabbitMq:Host` | `localhost` | Message broker. From the Dev Container: `host.docker.internal`; inside Docker Compose: `rabbitmq`. |
| `RabbitMq:Port` | `5672` | AMQP port. |
| `RabbitMq:VirtualHost` | `/` | RabbitMQ virtual host. |
| `RabbitMq:Username`, `RabbitMq:Password` | none; `appsettings.Development.json` has `realestate` / `realestate` | Required, checked at startup. Compose passes `RABBITMQ_USER` / `RABBITMQ_PASSWORD` from `docker/.env`. |
| `Frontend:Url` | `http://localhost:4200/` | Start of the links in emails. |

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

1. Start Mailpit and RabbitMQ: `docker compose up -d mailpit rabbitmq` in `docker/`.
2. In the Dev Container, from `services/Notification/API/`: `Smtp__Host=host.docker.internal RabbitMq__Host=host.docker.internal dotnet run` (if `docker/.env` sets another RabbitMQ user, also pass `RabbitMq__Username` and `RabbitMq__Password`).
3. Send a request from `Notification.Api.http` and open http://localhost:8025 to see the mail. To try an event, publish it from another service or from the RabbitMQ page (exchange `RealEstate.Contracts.Events:ContactExchanged`, see `shared/Contracts/README.md`).

## Run in Docker Compose

`docker compose up -d notification` in `docker/` builds the image (`services/Notification/Dockerfile`, build context = repository root, filtered by `Dockerfile.dockerignore`) and starts `re-notification` together with Mailpit and RabbitMQ. Inside Compose it sends to `mailpit:1025` and listens to `rabbitmq:5672`, and other Compose services call it at `http://notification:8080`. On the host it answers at http://localhost:5005, bound to `127.0.0.1` only (change the port with `NOTIFICATION_PORT` in `docker/.env`). Stop the Dev Container copy first if it also uses port 5005.
