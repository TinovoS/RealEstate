# RealEstate

A platform for brokering real estate sales: a seller offers a property, brokers compete to represent it, and the chosen broker sells it to a buyer.

Seminar project for the Software Development 2 course.

## Structure

| Folder | Contents |
|---|---|
| `services/` | 4 microservices (.NET) |
| `gateway/` | API Gateway |
| `shared/` | shared contracts between services |
| `frontend/` | Angular SPA |
| `docker/` | docker-compose and environment configuration |
| `docs/` | documentation and diagrams |

## Development environment (Dev Container)

Code is written and compiled in a container, so nobody installs the .NET SDK on their own computer and everyone has the same version.

**What it replaces:** a local installation of the .NET 10 SDK and the C# extensions for VS Code. Both are in the container.

**What it does not replace:** Docker Desktop and VS Code, which must be installed on the computer.

Getting started:

1. Start Docker Desktop.
2. In VS Code, install the **Dev Containers** extension (`ms-vscode-remote.remote-containers`).
3. Open the repository folder, press `F1` and choose **Dev Containers: Reopen in Container**.
4. Wait for the container to be created. The first time, an image of about 3 GB is downloaded.
5. Check in the VS Code terminal: `dotnet --version` should print `10.0.x`.

To return to a regular window: `F1`, then **Dev Containers: Reopen Folder Locally**. After changing the `.devcontainer/devcontainer.json` file, choose **Dev Containers: Rebuild Container**.

| Where | What runs there |
|---|---|
| Terminal in VS Code (container) | `dotnet` commands: build, running services, tests, migrations |
| Terminal on the computer (PowerShell) | `docker compose` commands from the `docker/` folder |

The repository folder is the same in both places, so file changes are visible immediately in the container and on the computer.

The configuration also installs the Claude Code extension and keeps its settings in the Docker volume `realestate-claude-config`. Anyone who does not use it can ignore it.

## Starting the environment

Type these commands on the computer, not in the Dev Container:

    cd docker
    copy .env.example .env
    docker compose up -d

| Service | Address |
|---|---|
| PostgreSQL | localhost:5432 (app / app) |
| pgAdmin | http://localhost:5050 (admin@admin.com / admin) |

## Status

The architecture is still being agreed on. The proposal is in `docs/`.
