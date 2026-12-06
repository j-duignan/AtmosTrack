# AtmosTrack

Cloud-based weather monitoring platform (ASP.NET Core MVC on .NET 10, EF Core, Open-Meteo, Azure).
Roadmap and progress: see `DEVELOPMENT_LOG.md`.

> **Status: Phase 3 (Dashboard) complete.** Dark responsive dashboard and forecast pages with live Open-Meteo data, charts and location search (see `docs/api.md`).
> Database, authentication, saved locations, history/analytics/alerts, map, worker functions and Azure deployment are **not implemented yet**; the History and Analytics pages are placeholders.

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
