# Image for the Notification service.
# Build from the repository root (it needs Directory.Build.props):
#   docker build -f services/Notification/Dockerfile -t realestate-notification .

# Stage 1: compile and publish with the full .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Shared MSBuild settings (target framework, nullable, implicit usings).
COPY Directory.Build.props .editorconfig ./

# Restore first, so the package layer is cached until a .csproj changes.
# shared/ holds the libraries every service uses (token check, event queues, event contracts).
COPY shared/Contracts/RealEstate.Contracts.csproj shared/Contracts/
COPY shared/Common/RealEstate.Common.csproj shared/Common/
COPY services/Notification/Core/Notification.Core.csproj services/Notification/Core/
COPY services/Notification/App/Notification.App.csproj services/Notification/App/
COPY services/Notification/Infrastructure/Notification.Infrastructure.csproj services/Notification/Infrastructure/
COPY services/Notification/API/Notification.Api.csproj services/Notification/API/
RUN dotnet restore services/Notification/API/Notification.Api.csproj

COPY shared/Contracts/ shared/Contracts/
COPY shared/Common/ shared/Common/
COPY services/Notification/Core/ services/Notification/Core/
COPY services/Notification/App/ services/Notification/App/
COPY services/Notification/Infrastructure/ services/Notification/Infrastructure/
COPY services/Notification/API/ services/Notification/API/
RUN dotnet publish services/Notification/API/Notification.Api.csproj -c Release -o /app --no-restore

# Stage 2: run on the small ASP.NET runtime image (no SDK, no source code).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# The base image listens on port 8080 and provides a non-root user.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Notification.Api.dll"]
