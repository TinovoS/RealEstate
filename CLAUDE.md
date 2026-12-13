# RealEstate

Seminar project (Software Development 2): a platform for brokering real estate sales. It has four .NET 10 microservices, a YARP gateway, an Angular frontend and PostgreSQL. The overview for people is in `README.md`.

## Structure

| Path | Part |
|---|---|
| `services/Identity/` | Identity service (`API`, `Core`, `Infrastructure`): registration, login, JWTs, profiles. Only this service uses `auth_db`. |
| `services/Property/` | Property service (no code yet): properties, images, prices, statuses `Draft → OpenForBrokers → Represented → Listed → Sold`. Uses `main_db`, tables `property_*`. |
| `services/Brokerage/` | Brokerage service (no code yet): broker offers, broker choice, representation contract. Uses `main_db`, tables `brokerage_*`. |
| `services/Sales/` | Sales service (no code yet): buyer offers, counteroffers, sales. Uses `main_db`, tables `sales_*`. |
| `services/Notification/` | Notification service (port 5005, no database): sends email over SMTP, locally to Mailpit. Internal, no gateway route. Layers `Core`, `App`, `Infrastructure`, `API` and `Tests`. |
| `gateway/Gateway.Api/` | YARP API Gateway (port 5000): the single entry point for the frontend. It forwards by route prefix and handles CORS. |
| `shared/Contracts/` | Shared event classes between services (empty). |
| `frontend/` | Angular 22 SPA (port 4200): login, registration and a base home page, talks only to the gateway. |
| `docker/` | `docker-compose.yaml` (Postgres 18 `re-postgres`, pgAdmin `re-pgadmin`, gateway `re-gateway` on port 5000, frontend `re-frontend` on port 4200, Mailpit `re-mailpit`: fake SMTP on 1025 that catches all mail, inbox page on 8025; services reach it as `mailpit:1025` in Compose or `host.docker.internal:1025` from the Dev Container; Notification `re-notification` on `127.0.0.1:5005`, `http://notification:8080` inside Compose), `postgres/init.sql` (creates `auth_db` and `main_db`), `.env.example`. |
| `docs/` | Architecture proposal and team agreements. |
| `.github/workflows/` | CI (`build.yml`: jobs `build` and `test` for the .NET solution, `frontend` for `npm ci`, `ng build` and `ng test` on Node 24, `docker` checks `docker-compose.yaml`, builds the gateway, Notification and frontend images and checks that each starts and answers on port 8080) and the check that keeps `main` locked (`locked-main.yml`). `.github/dependabot.yml`: every Monday Dependabot opens pull requests against `develop` for NuGet (all projects in `RealEstate.slnx`), npm (`frontend/`) and GitHub Actions; minor and patch updates are grouped, major updates are skipped (Microsoft.* stays on 10.0.x). |
| `.devcontainer/` | Dev Container with the .NET 10 SDK. |
| `RealEstate.slnx`, `Directory.Build.props`, `.editorconfig`, `dotnet-tools.json` | Solution, shared MSBuild settings, formatting, local `dotnet-ef`. |

## Rules for every service (mandatory)

- **Every service must expose `GET /health`** that answers `200` when the service runs (`builder.Services.AddHealthChecks()` and `app.MapHealthChecks("/health")` in `Program.cs`). The gateway calls it every 10 s; a service without it is marked Unhealthy after about 20 s, and then the gateway answers `503` for all of its routes, even when the service itself works. Identity and Notification have it; Property, Brokerage and Sales must add it from their first commit.
- Step-by-step guide for a new service (projects, `Program.cs`, token check, database, tests, gateway, Docker, checklist): `docs/new-service.md`. Adding a frontend page (feature folder, service through the gateway, error messages, route under the shell, tests, checklist): `docs/frontend.md`.

## Identity service (`services/Identity/`, port 5001)

Dependencies point to Core: `API` → `Core` + `Infrastructure`, `Infrastructure` → `Core`.

| Project | Contents |
|---|---|
| `Core/` (`Identity.Core`) | The `UserAccount` entity and `IUserAccountRepository`, the base `IRepository`, `UserRole` and the exceptions. No NuGet packages. |
| `Infrastructure/` (`Identity.Infrastructure`) | `PostgreSql/`: `AuthenticationDbContext`, the base `Repository<T>`, `UserAccountRepository`, the migrations and `AddPostgreSqlServices`. |
| `API/` (`Identity.Api`) | `Program.cs`, `UserAccessTokenOptions`, and the `Controllers`, `Services`, `Models` and `Utilities` folders. |

## Notification service (`services/Notification/`, port 5005)

- Clean Architecture: `API` → `App` + `Infrastructure` (registration only), `App` → `Core`, `Infrastructure` → `Core`. Core has no NuGet packages.
- `Core`: `EmailMessage` (`Create` checks the rules: one bare address, one line subject ≤ 200, body ≤ 50,000; otherwise `BusinessRuleViolationException` with errors per field), `IEmailSender`, `EmailDeliveryException`. `App`: `INotificationService`/`NotificationService`, DTO `SendEmailRequest`. `Infrastructure/Email`: `SmtpEmailSender` (MailKit 5.1.0, new connection per message), `SmtpOptions` (section `Smtp`: `Host`, `Port`, `Security` None/StartTls/SslOnConnect, `FromAddress`, `FromName`, `TimeoutSeconds`; validated at startup), `AddSmtpEmailServices`.
- Endpoints: `GET /health`; `POST /notifications/email` `{to, subject, body}` → 204, 400 ValidationProblem, 503 when the mail server is down. Internal: no gateway route. Every call except `/health` needs header `X-Api-Key` = `ApiKey:Key` (≥ 32 chars, checked at startup; local key in `appsettings.Development.json`, Compose `NOTIFICATION_API_KEY`), otherwise 401 ProblemDetails (`API/Security/ApiKeyMiddleware`, fixed-time compare). Events (`shared/Contracts`) come when the team picks the messaging approach; the options (HTTP call, queue, outbox table) are compared in `docs/notification-options.md` (proposal for the team).
- **Docker**: `services/Notification/Dockerfile` (same two-stage shape as the gateway, non-root, port 8080; build context is the repo root, filtered by `services/Notification/Dockerfile.dockerignore`, tests left out). Compose service `notification` (`re-notification`, `127.0.0.1:5005:8080`, starts after Mailpit is healthy, `Smtp__Host=mailpit`); port override `NOTIFICATION_PORT`.
- Tests: `services/Notification/Tests` (xUnit, 29 tests, no Mailpit needed: a tiny SMTP server inside the test checks the real MailKit send). Details: `services/Notification/README.md`.

## Gateway (`gateway/Gateway.Api/`, port 5000)

- Exempt from the Clean Architecture layers (ADR 0001): one project with plain folders. `Program.cs` only calls extension methods: `Extensions/ServiceCollectionExtensions.cs` (`AddGatewayCors`, `AddGatewayProxy`, `AddGatewayProblemDetails`, `AddGatewayRateLimiting`, `AddGatewayHealthChecks`) and `Extensions/WebApplicationExtensions.cs` (`UseGatewayPipeline`, `MapGatewayEndpoints`). Typed, validated options in `Options/` (`GatewayCorsOptions`, `AuthRateLimitOptions`), middleware in `Middleware/`, readiness in `Health/`. No authentication, controllers, Swagger or database.
- Pipeline order: `CorrelationIdMiddleware` → `UseStatusCodePages` (ProblemDetails) → `UseCors()` (answers preflight itself) → `UseRateLimiter()` → `/health`, `/health/ready`, `MapReverseProxy()`.
- **Correlation ID**: `X-Correlation-Id` is kept if valid (1–128 chars of `[A-Za-z0-9._:-]`), otherwise a new GUID. It is forwarded to the service, returned to the client (CORS exposes it) and put in the log scope as `CorrelationId`.
- **Errors**: only errors the gateway makes itself get `application/problem+json` with `status`, `title`, `correlationId`: unknown path 404, service down 502, no healthy destination 503, timeout 504, rate limit 429. Errors from a service pass through unchanged.
- **Rate limit**: route `auth` has `RateLimiterPolicy: auth`, fixed window per client IP (`RateLimiting:Auth`, default 10 per 60 s) → 429 + `Retry-After`. `X-Forwarded-For` is not trusted yet (behind a proxy all clients share one IP).
- **Timeouts and health**: each cluster has `HttpRequest:ActivityTimeout` 30 s (→ 504) and active health checks on the service's `GET /health` every 10 s with a 15 s probe timeout (Identity's first `/health` after start takes ~11 s; with 5 s it was cancelled every time and Identity stayed Unhealthy) (`AvailableDestinationsPolicy: HealthyAndUnknown`). A cluster marked Unhealthy answers 503 at once. **Every service must expose `GET /health`** (Identity has it), otherwise the gateway marks it Unhealthy and returns 503 for its routes. `/health` = gateway liveness only; `/health/ready` = JSON with the state of each cluster (503 if any is Unhealthy).
- `appsettings.json`: `Cors:AllowedOrigins` = `http://localhost:4200`. `ReverseProxy` has 11 routes (`/api/<prefix>/{**catch-all}`, each with the `PathRemovePrefix: /api` transform, because the services have no `/api` prefix) and 5 clusters (`identity`, `property`, `brokerage`, `sales` with `/api/bids`, `/api/transactions`, `/api/auctions`, and `review` with `/api/reviews`), each with destination `d1` on `localhost:5001–5004` and `5006` (Review; 5005 is Notification). In Docker Compose the address is overridden with env, e.g. `ReverseProxy__Clusters__identity__Destinations__d1__Address=http://identity-api:8080/`. `Cors:AllowedOrigins` must never be `*` (startup fails).
- **Docker**: `gateway/Dockerfile` (two stages, `aspnet:10.0` runtime, non-root, port 8080; build context is the repo root, filtered by `gateway/Dockerfile.dockerignore`). Compose service `gateway` (`re-gateway`, `5000:8080`) calls the services on the host (`http://host.docker.internal:5001/`–`5004/`, Review `5006/`) until they get their own Compose services; override with `IDENTITY_URL`, `PROPERTY_URL`, `BROKERAGE_URL`, `SALES_URL`, `REVIEW_URL` in `docker/.env`.
- Package `Yarp.ReverseProxy` 2.3.0 (no net10 target, runs through net8); everything else is built into ASP.NET Core. Sample requests: `Gateway.Api.http`; details in `gateway/README.md`.
- Tests: `gateway/Gateway.Api.Tests` (xUnit, `WebApplicationFactory<Program>`, 95 tests). They run in memory with fake Kestrel backends and need no database or running services, so CI runs them: routes and `/api` stripping, CORS, options validation, correlation ID, ProblemDetails, rate limit, timeouts, `/health` and `/health/ready`. Shared helpers: `GatewayTestHelpers.cs`.

## Frontend (`frontend/`, port 4200)

- Angular 22.3, Node 24 (Dev Container feature), standalone components, signals, zoneless, scss, no SSR. Tests: Vitest through `ng test` (44 tests); CI job `frontend` runs `npm ci`, `ng build` and `ng test`. Generated with Angular CLI 22.3.1.
- API base URL `http://localhost:5000/api` in `src/environments/environment.ts`; the app never calls a service directly.
- `src/app/core/auth/`: `AuthService` (login via `POST auth/login`; `register` = `POST auth/register` then login; session = token + user in `localStorage` key `realestate.session`, `isLoggedIn` checks `expiresAt`), `authInterceptor` (Bearer header on gateway calls; 401 outside login → sign out and `/login`), `authGuard` and `guestGuard`. `src/app/core/users/UserService` → `GET users/{id}`, `PATCH users/{id}` (name), `PUT users/{id}/password`.
- Routes (lazy pages in `src/app/features/`): `''` → `home`, `login` and `register` (guestGuard), then a `''` route with authGuard that loads `core/layout/ShellComponent` (top bar: Home, Profile, user name, Sign out, and a `<router-outlet>`) with the children `home` and `profile`, `**` → `features/not-found` ("Page not found" with the address and a link home, no guard). **New pages for signed-in users go in as children of the shell route** (and a link in `ShellComponent.links`). The profile page changes the name (`AuthService.updateName` keeps the stored session in step) and the password (current + new typed twice; a wrong current password comes back as a 400 and counts as a failed login in Identity). `src/app/core/http/http-errors.ts`: `describeHttpError` (one message per status: 0 gateway unreachable, 400, 401, 403, 404, 429 with `Retry-After`, 502/503 service down, 504 timeout, other) and `validationMessages` (field errors of a 400 ValidationProblemDetails); pages handle their own cases first and fall back to it (login: `describeLoginError`, 400/401 = wrong credentials); the home page shows it when the profile does not load; register shows the field errors of a 400 (e.g. password rules) and the title of a 409 (email taken). Role choices: Buyer, Seller, Broker.
- **Docker**: `frontend/Dockerfile` (`node:24-alpine` build → `nginxinc/nginx-unprivileged:alpine`, non-root, port 8080; build context `frontend/`, filtered by `frontend/.dockerignore`). `frontend/nginx.conf` sends unknown paths to `index.html` (SPA routes survive a reload), no cache for `index.html`, long cache for hashed files. Compose service `frontend` (`re-frontend`, `4200:8080`, depends on `gateway`). It must stay on host port 4200, the only origin the gateway allows. The API URL is built into the bundle at build time.
