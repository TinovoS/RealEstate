# Image for the Brokerage service.
# Build from the repository root (it needs Directory.Build.props and shared/):
#   docker build -f services/Brokerage/Dockerfile -t realestate-brokerage .

# Stage 1: compile and publish with the full .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Shared MSBuild settings (target framework, nullable, implicit usings).
COPY Directory.Build.props .editorconfig ./

# Restore first, so the package layer is cached until a .csproj changes.
COPY shared/Contracts/RealEstate.Contracts.csproj shared/Contracts/
COPY shared/Common/RealEstate.Common.csproj shared/Common/
COPY services/Brokerage/Core/Brokerage.Core.csproj services/Brokerage/Core/
COPY services/Brokerage/App/Brokerage.App.csproj services/Brokerage/App/
COPY services/Brokerage/Infrastructure/Brokerage.Infrastructure.csproj services/Brokerage/Infrastructure/
COPY services/Brokerage/API/Brokerage.Api.csproj services/Brokerage/API/
RUN dotnet restore services/Brokerage/API/Brokerage.Api.csproj

COPY shared/ shared/
COPY services/Brokerage/ services/Brokerage/
RUN dotnet publish services/Brokerage/API/Brokerage.Api.csproj -c Release -o /app --no-restore

# Stage 2: run on the small ASP.NET runtime image (no SDK, no source code).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# The base image listens on port 8080 and provides a non-root user.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Brokerage.Api.dll"]
