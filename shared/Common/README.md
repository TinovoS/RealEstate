# RealEstate.Common

Shared setup for the API project of every service: the token check, `GET /health`, errors as ProblemDetails and the API page. Two lines in `Program.cs` instead of copying about 80 lines from Identity.

## Use it

1. Reference it from the **API** project only (not from Core, App or Infrastructure):

   ```bash
   dotnet add services/Property/API reference shared/Common/RealEstate.Common.csproj
   ```

2. `Program.cs`:

   ```csharp
   using RealEstate.Common.Hosting;

   var builder = WebApplication.CreateBuilder(args);

   builder.Services.AddRealEstateServiceDefaults(builder.Configuration); // token check, health, ProblemDetails, OpenAPI
   builder.Services.AddPostgreSqlServices(builder.Configuration);        // your own registrations
   builder.Services.AddScoped<IPropertyService, PropertyService>();
   builder.Services.AddControllers();

   var app = builder.Build();

   app.UseRealEstateServiceDefaults("Property API"); // right after Build(), before MapControllers()
   app.MapControllers();

   app.Run();

   public partial class Program;
   ```

3. Set the signing key (the same value as Identity's `Jwt:Key`, at least 32 characters) in `API/appsettings.Development.json` for local work, or as the environment variable `Jwt__Key` in Docker. Never commit a real key.

   ```json
   { "Jwt": { "Key": "<same value as in services/Identity/API/appsettings.Development.json>" } }
   ```

4. Protect the actions:

   ```csharp
   using RealEstate.Common.Authentication;

   [ApiController]
   [Route("properties")]
   [Authorize]                                       // any signed-in user
   public class PropertiesController(IPropertyService properties) : ControllerBase
   {
       [HttpPost]
       [Authorize(Roles = RealEstateRoles.Seller)]   // sellers only
       public async Task<IActionResult> Create(CreatePropertyRequest request)
       {
           var sellerId = User.GetUserId();          // Guid? from the "sub" claim
           ...
       }
   }
   ```

## What the two calls do

| Call | Adds |
|---|---|
| `AddRealEstateServiceDefaults(configuration)` | `AddProblemDetails()`, `AddHealthChecks()`, `AddRealEstateJwt(configuration)`, `AddRealEstateOpenApi()` |
| `UseRealEstateServiceDefaults(title)` | `UseExceptionHandler()` (500 as ProblemDetails, no exception text), `UseStatusCodePages()` (empty 401/403/404 as ProblemDetails), in Development `/openapi/v1.json` and the Scalar page at `/api` with an Authorize field, `UseAuthentication()`, `UseAuthorization()`, `GET /health` (no token; the gateway calls it every 10 s) |

Each part can also be used alone, e.g. only `builder.Services.AddRealEstateJwt(builder.Configuration)`.

## Token rules (the same as Identity)

| Setting (`Jwt` section) | Default | Rule |
|---|---|---|
| `Issuer` | `identity-service` | must match the token |
| `Audience` | `realestate` | must match the token |
| `Key` | none | required, at least 32 characters; without it the service does not start |
| `ClockSkew` | `00:00:30` | allowed clock difference, at most 5 minutes |

- The signature (HMAC-SHA256) and the lifetime are always checked. A missing, expired or wrong token gives 401; a valid token with the wrong role gives 403.
- Claims keep their short names (`MapInboundClaims = false`): `sub` = user id, `email`, `name`, `role` (`Buyer`, `Seller`, `Broker`). Names are in `RealEstateClaims`, roles in `RealEstateRoles`.
- `User.GetUserId()`, `User.GetEmail()`, `User.GetRole()` read them in a controller.

## Docker

The service image needs this folder too. In `services/<Name>/Dockerfile.dockerignore` add `!shared/Common/`, and in the Dockerfile copy `shared/Common/RealEstate.Common.csproj` before `dotnet restore` and `shared/Common/` before `dotnet publish`, the same way as the service's own projects.

## Tests

`shared/Common.Tests` starts a tiny service in memory with this setup and checks: `/health` without a token, a valid token and its claims, 401 for a missing, wrong-key, wrong-issuer, wrong-audience or expired token, 403 for the wrong role, 500 without exception text, startup failure without `Jwt:Key`, and the API description in Development only.

```bash
dotnet test shared/Common.Tests
```
