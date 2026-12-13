# API Gateway

Single entry point for the frontend; forwards requests to the matching service.

- Listens on port 5000; liveness at `/health` (plain `Healthy`, gateway only), readiness at `/health/ready`.
- Clients call `/api/<prefix>/...`; the gateway strips `/api` before forwarding, because the services have no `/api` prefix (e.g. `/api/auth/login` → `/auth/login`).
- CORS allows only `http://localhost:4200` (config `Cors:AllowedOrigins`, bound to `GatewayCorsOptions`); the gateway refuses to start if the list is empty or contains `*`.
- Correlation ID: every request gets an `X-Correlation-Id`. A client value is kept if it has 1-128 characters from `[A-Za-z0-9._:-]`; otherwise the gateway generates a GUID. The id is forwarded to the service, returned on every response, stored in `HttpContext.Items["CorrelationId"]` and added to the logging scope as `CorrelationId`. CORS exposes `X-Correlation-Id` and `Retry-After` to the browser.
- Errors the gateway produces itself (unknown path 404, backend unreachable 502, no healthy backend 503, other proxy failures such as a 504 timeout) return `application/problem+json` with `status`, `title` and `correlationId` (same value as the `X-Correlation-Id` header). Exception text is never included. Error responses from a service, including empty ones, are passed through unchanged. Registered in `AddGatewayProblemDetails`; the filter is `Middleware/GatewayErrorHandler.cs`.
- Rate limiting: the `auth` route (`/api/auth/*`) has `"RateLimiterPolicy": "auth"` in the `ReverseProxy` config; no other route is limited. Each client IP gets `RateLimiting:Auth:PermitLimit` requests per `RateLimiting:Auth:WindowSeconds` (default 10 per 60 s, fixed window, no queue; bound to `AuthRateLimitOptions`, and the gateway refuses to start if either value is zero or negative). Over the limit the gateway returns 429 with `Retry-After` (whole seconds, rounded up, minimum 1) and a ProblemDetails body. CORS preflight requests are not counted. The key is the connection's IP (`unknown` when missing); `X-Forwarded-For` is not trusted, so behind a proxy or Docker all clients share one budget.
- Timeouts: every cluster sets `HttpRequest:ActivityTimeout` in its `ReverseProxy:Clusters:<id>` config (30 s for identity, property, brokerage, sales and review). Override it per cluster with `ReverseProxy:Clusters:<id>:HttpRequest:ActivityTimeout` (environment variable `ReverseProxy__Clusters__<id>__HttpRequest__ActivityTimeout`). It is an idle (activity) timeout, not a total limit. The timer restarts whenever the service sends data, so a slow but steady response is not cut off. If a service sends nothing for that long, the gateway cancels the call and returns 504 with a ProblemDetails body.
- Readiness: YARP active health checks probe each cluster's `/health`. Settings are `ReverseProxy:Clusters:<id>:HealthCheck:Active` (`Enabled`, `Interval` 10 s, `Timeout` 15 s (a service's first `/health` after start can take ~11 s, e.g. Identity warming up its database connection; a shorter timeout cancels that first probe every time and keeps the cluster Unhealthy), `Policy` ConsecutiveFailures, `Path`); environment variable form `ReverseProxy__Clusters__<id>__HealthCheck__Active__Interval`. `/health/ready` returns JSON with `status` and `clusters` (Healthy / Unhealthy / Unknown = not probed yet). It answers 503 if any cluster is Unhealthy, otherwise 200 (Degraded if any cluster is Unknown). A cluster becomes Unhealthy after 2 failed probes in a row; a cluster with active checks disabled stays Unknown. `HealthCheck:AvailableDestinationsPolicy` is `HealthyAndUnknown`, so once a cluster is Unhealthy its routes answer 503 ProblemDetails (no available destinations) instead of 502. In dev this happens to property, brokerage, sales and review until those services exist.
- Code layout: `Program.cs` only calls extension methods from `Extensions/`; typed settings live in `Options/`; middleware lives in `Middleware/`; `Health/` holds the readiness check and its JSON writer.
- Tests: `dotnet test gateway/Gateway.Api.Tests` (in memory, no running services needed).
- Docker: `gateway/Dockerfile` builds a two-stage image (SDK build, then `aspnet:10.0` runtime as a non-root user, port 8080); the build context is the repository root and `gateway/Dockerfile.dockerignore` limits it to the gateway. In `docker/docker-compose.yaml` the `gateway` service (`re-gateway`) maps port 5000 to 8080. The services do not run in Compose yet, so by default it calls them on the host at `http://host.docker.internal:5001/`–`5004/` and `5006/` (Review); override with `IDENTITY_URL`, `PROPERTY_URL`, `BROKERAGE_URL`, `SALES_URL` or `REVIEW_URL` in `docker/.env`. A service started in the Dev Container is reachable only once its port is forwarded to the host (VS Code does this for `dotnet run` in its terminal).

```bash
cd docker
docker compose up -d --build postgres gateway
```

| Prefix | Service |
|---|---|
| `auth`, `users`, `brokers` | Identity (5001) |
| `properties` | Property (5002) |
| `broker-offers`, `contracts`, `brokerage` | Brokerage (5003) |
| `bids`, `transactions`, `auctions` | Sales (5004) |
| `reviews` | Review (5006) |
