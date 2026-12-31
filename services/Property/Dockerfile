# Image for the Property service.
# Build from the repository root (it needs Directory.Build.props and shared/):
#   docker build -f services/Property/Dockerfile -t realestate-property .

# Stage 1: compile and publish with the full .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Shared MSBuild settings (target framework, nullable, implicit usings).
COPY Directory.Build.props .editorconfig ./

# Restore first, so the package layer is cached until a .csproj changes.
COPY shared/Contracts/RealEstate.Contracts.csproj shared/Contracts/
COPY shared/Common/RealEstate.Common.csproj shared/Common/
COPY services/Property/Core/Property.Core.csproj services/Property/Core/
COPY services/Property/App/Property.App.csproj services/Property/App/
COPY services/Property/Infrastructure/Property.Infrastructure.csproj services/Property/Infrastructure/
COPY services/Property/API/Property.Api.csproj services/Property/API/
RUN dotnet restore services/Property/API/Property.Api.csproj

COPY shared/ shared/
COPY services/Property/ services/Property/
RUN dotnet publish services/Property/API/Property.Api.csproj -c Release -o /app --no-restore

# Stage 2: run on the small ASP.NET runtime image (no SDK, no source code).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# The base image listens on port 8080 and provides a non-root user.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Property.Api.dll"]
