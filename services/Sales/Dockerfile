# Image for the Sales service.
# Build from the repository root (it needs Directory.Build.props and shared/):
#   docker build -f services/Sales/Dockerfile -t realestate-sales .

# Stage 1: compile and publish with the full .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Shared MSBuild settings (target framework, nullable, implicit usings).
COPY Directory.Build.props .editorconfig ./

# Restore first, so the package layer is cached until a .csproj changes.
COPY shared/Contracts/RealEstate.Contracts.csproj shared/Contracts/
COPY shared/Common/RealEstate.Common.csproj shared/Common/
COPY services/Sales/Core/Sales.Core.csproj services/Sales/Core/
COPY services/Sales/Infrastructure/Sales.Infrastructure.csproj services/Sales/Infrastructure/
COPY services/Sales/API/Sales.Api.csproj services/Sales/API/
RUN dotnet restore services/Sales/API/Sales.Api.csproj

COPY shared/ shared/
COPY services/Sales/ services/Sales/
RUN dotnet publish services/Sales/API/Sales.Api.csproj -c Release -o /app --no-restore

# Stage 2: run on the small ASP.NET runtime image (no SDK, no source code).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# The base image listens on port 8080 and provides a non-root user.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sales.Api.dll"]
