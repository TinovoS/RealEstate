# API Gateway

Single entry point for the frontend; forwards requests to the matching service.

- Listens on port 5000; health check at `/health`.
- Clients call `/api/<prefix>/...`; the gateway strips `/api` before forwarding, because the services have no `/api` prefix (e.g. `/api/auth/login` → `/auth/login`).
- CORS allows only `http://localhost:4200` (config `Cors:AllowedOrigins`, bound to `GatewayCorsOptions`); the gateway refuses to start if the list is empty or contains `*`.
- Code layout: `Program.cs` only calls extension methods from `Extensions/`; typed settings live in `Options/`.
- Tests: `dotnet test gateway/Gateway.Api.Tests` (in memory, no running services needed).

| Prefix | Service |
|---|---|
| `auth`, `users`, `brokers` | Identity (5001) |
| `properties` | Property (5002) |
| `broker-offers`, `contracts`, `brokerage` | Brokerage (5003) |
| `bids`, `transactions` | Sales (5004) |
