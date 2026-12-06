# AtmosTrack

Cloud-based weather monitoring platform (ASP.NET Core MVC on .NET 10, EF Core, Open-Meteo, Azure).
Roadmap and progress: see `DEVELOPMENT_LOG.md`.

> **Status: Phase 2 (Weather API) complete.** Current weather, hourly+7-day forecast and location search work against Open-Meteo (see `docs/api.md`).
> Dashboard UI, database, authentication, history/analytics/alerts, worker functions and Azure deployment are **not implemented yet**.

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
