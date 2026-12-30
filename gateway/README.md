# API Gateway

Single entry point for the frontend; forwards requests to the matching service.

- It listens on port 5000. `/health` says that the gateway runs. It does not check the services.
- It forwards each path unchanged, for example `/auth/login`. It does not check the token.
- CORS allows `http://localhost:4200`. `Cors:AllowedOrigins` replaces this origin. The browser can read `Retry-After`.
- Errors that the gateway makes itself are `application/problem+json` with `status`, `title` and `traceId`. Errors from a service pass through unchanged.
- `/auth` accepts 10 requests per minute per client IP. Then the gateway returns 429 with `Retry-After`.
- Behind a proxy, set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Without it, all clients share one budget.
- A service that sends nothing for 30 s gives 504 (`HttpRequest:ActivityTimeout` of the cluster).
- The gateway calls `/health` of each service every 10 s. After about 20 s of failures, the routes of that service give 503 at once.
- All startup is in `API/Program.cs`. Routes and addresses are in `API/appsettings.json`.
- Tests: `dotnet test gateway/Tests`. They need no running services.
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
