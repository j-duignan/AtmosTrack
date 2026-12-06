# AtmosTrack

Cloud-based weather monitoring platform (ASP.NET Core MVC on .NET 10, EF Core, Open-Meteo, Azure).
Roadmap and progress: see `DEVELOPMENT_LOG.md`.

> **Status: Phase 5 (Advanced features) complete.** History, analytics, alerts, multi-location monitor, Leaflet map and a scheduled collection Worker (see `docs/api.md`, `docs/worker.md`).
> Azure deployment (App Service, Azure SQL, Functions, Key Vault, CI/CD) is **not done yet**, and the Functions host has not been run locally. AI weather summaries are a future extension point only.

## Structure

| Project | Purpose |
|---|---|
| `src/AtmosTrack.Web` | MVC controllers, views, API endpoints, frontend |
| `src/AtmosTrack.Core` | Entities, DTOs, interfaces, business logic (no infrastructure dependencies) |
| `src/AtmosTrack.Infrastructure` | EF Core, repositories, Open-Meteo clients |
| `src/AtmosTrack.Worker` | Azure Functions (isolated worker) timer triggers |
| `tests/AtmosTrack.UnitTests` | xUnit unit tests |
| `tests/AtmosTrack.IntegrationTests` | xUnit + `WebApplicationFactory` tests |

Dependencies: Web → Core, Infrastructure; Worker → Core, Infrastructure; Infrastructure → Core.

## Prerequisites

- .NET SDK 10.0.x
- Later phases: SQL Server / LocalDB, Azure Functions Core Tools, Azurite, Azure CLI

## Run locally

```powershell
dotnet build
dotnet test
dotnet run --project src/AtmosTrack.Web --launch-profile http   # http://localhost:5144
```

Health check: `GET /health`.

## Database setup (local)

Requires SQL Server LocalDB (installed with Visual Studio). The default connection string targets `(localdb)\MSSQLLocalDB`, database `AtmosTrack`. In Development the app applies migrations automatically at startup. To apply them manually:

```powershell
dotnet tool restore
dotnet ef database update --project src/AtmosTrack.Infrastructure --startup-project src/AtmosTrack.Web
```

Override the connection string with the `ConnectionStrings__DefaultConnection` environment variable. See `docs/database.md` for schema, migrations and security notes.
