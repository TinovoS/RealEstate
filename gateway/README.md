# API Gateway

Single entry point for the frontend; forwards requests to the matching service.

- Listens on port 5000; health check at `/health`.
- Clients call `/api/<prefix>/...`; the gateway strips `/api` before forwarding, because the services have no `/api` prefix (e.g. `/api/auth/login` → `/auth/login`).
- CORS allows only `http://localhost:4200` (config `Cors:AllowedOrigins`, bound to `GatewayCorsOptions`); the gateway refuses to start if the list is empty or contains `*`.
- Correlation ID: every request gets an `X-Correlation-Id`. A client value is kept if it has 1-128 characters from `[A-Za-z0-9._:-]`; otherwise the gateway generates a GUID. The id is forwarded to the service, returned on every response, stored in `HttpContext.Items["CorrelationId"]` and added to the logging scope as `CorrelationId`. CORS exposes `X-Correlation-Id` and `Retry-After` to the browser.
- Code layout: `Program.cs` only calls extension methods from `Extensions/`; typed settings live in `Options/`; middleware lives in `Middleware/`.
- Tests: `dotnet test gateway/Gateway.Api.Tests` (in memory, no running services needed).

| Prefix | Service |
|---|---|
| `auth`, `users`, `brokers` | Identity (5001) |
| `properties` | Property (5002) |
| `broker-offers`, `contracts`, `brokerage` | Brokerage (5003) |
| `bids`, `transactions` | Sales (5004) |
