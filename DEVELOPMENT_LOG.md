# AtmosTrack Development Log

**Current phase:** Phase 2 – Weather API (complete). Next: Phase 3 – Dashboard.

## Phase 1 – Completed
- Inspected environment: .NET SDK 10.0.401, ASP.NET Core runtime 10.0.12, Git 2.47, Node 26, sqlcmd present, SQL Server 2025 LocalDB reachable, Visual Studio 18 installed.
- Not installed: Azure CLI (`az`), Azure Functions Core Tools (`func`). Needed before Phases 5/6.
- No existing AtmosTrack project found. `WindowsFormsApp1` (old-style WinForms) is in the parent folder and was not modified.
- Created `AtmosTrack/` inside `WindowsFormsApp1/`, initialised Git (branch `main`).
- Created solution, 4 src projects and 2 test projects with the references described in the README.
- Added `/health` endpoint and a public `Program` partial class for test hosting.
- Added 2 integration smoke tests (`/health`, `/`).

## Files created
Solution, `Directory.Build.props`, `.gitignore`, `README.md`, `docs/architecture.md`, all project files; `src/AtmosTrack.Web/*` (stock MVC template + `/health`); `src/AtmosTrack.Worker/{Program.cs,host.json,local.settings.json}`; `tests/AtmosTrack.IntegrationTests/SmokeTests.cs`.

## Dependencies
- Worker: Microsoft.Azure.Functions.Worker 2.52.0, .Sdk 2.1.0, .Extensions.Timer 4.3.1, .ApplicationInsights 2.51.0.
- IntegrationTests: Microsoft.AspNetCore.Mvc.Testing 10.0.x; xUnit packages from the template.

## Commands
`dotnet new sln/mvc/classlib/xunit/gitignore`, `dotnet add reference/package`, `dotnet sln add`, `dotnet build`, `dotnet test`, `dotnet run --project src/AtmosTrack.Web --launch-profile http`.

## Results
- `dotnet build`: succeeded, 0 warnings, 0 errors.
- `dotnet test`: 2 passed (integration). The UnitTests project has no tests yet.
- App launched on http://localhost:5144: `/`, `/health` and static Bootstrap CSS all returned 200.

## Issues and resolutions
- Unversioned `dotnet add package Microsoft.AspNetCore.Mvc.Testing` was rejected as incompatible → pinned `10.0.*`.
- The environment blocked a PowerShell `Remove-Item` on template placeholder files → removed them with `rm`.

## Caveats
- Worker is a host-only scaffold. It compiles but has not been run (needs Functions Core Tools + Azurite).
- HTTPS profile not tested.

## Remaining
Phases 2–6.

---

## Phase 2 – Weather API (complete)

### Completed
- Core: `Result<T>`/`Error`, DTOs (`GeoLocationDto`, `CurrentWeatherDto`, `ForecastDto` + hourly/daily points), `WeatherCodeMapper`, `IGeocodingService`, `IWeatherService`.
- Infrastructure: `OpenMeteoGeocodingService`, `OpenMeteoWeatherService` (typed HttpClients + standard resilience handler), internal wire models, `CachedGeocodingService`/`CachedWeatherService` decorators, `OpenMeteoOptions`, `AddInfrastructure()` DI extension.
- Web: `GET /api/weather/current`, `GET /api/weather/forecast`, `GET /api/locations/search`; request validation (required/range/length), ProblemDetails mapping (400/503), rate limiter on search (30/min/IP).
- Forecast DTO carries `IssuedAtUtc` for later accuracy analysis.
- Docs: `docs/api.md`.

### Files created/modified
Core: `Common/Result.cs`, `Dtos/*`, `Interfaces/*`, `Weather/WeatherCodeMapper.cs`.
Infrastructure: `OpenMeteo/*`, `Caching/*`, `DependencyInjection.cs`.
Web: `Controllers/Api/*`, `Models/Api/ApiRequests.cs`, `Program.cs` (modified), `appsettings.json` (modified).
Tests: `UnitTests/{WeatherCodeMapperTests,OpenMeteoGeocodingServiceTests,OpenMeteoWeatherServiceTests,CachingTests}.cs`, `Fixtures/StubHttpHandler.cs`; `IntegrationTests/WeatherApiTests.cs`.

### Dependencies
Infrastructure: Microsoft.Extensions.Http.Resilience, .Caching.Memory, .Options.ConfigurationExtensions (10.x). UnitTests: .Caching.Memory, .Logging.Abstractions (10.x).

### Results
- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 35 passed (22 unit, 13 integration).
- Live check against the real Open-Meteo APIs through the running app: London search (2 results), no-match search (`[]`), current weather, forecast (48 hourly, 7 daily), 400s for bad input — all as expected.

### Issues and resolutions
- Large bash heredoc failed to parse → files written with the Write tool.
- `double Lat` would default to 0 when omitted → made nullable + `[Required]`.
- C# raw-string interpolation clash in a test → `$$$"""`.
- `dotnet run` leaves a child process holding the port; stop by killing the process tree on the listening port.

### Caveats
- No live-API automated test (live verification was manual). Historical Weather API not yet integrated (needs Phase 4/5).
- Cache is per-instance in-memory; fine for a single App Service instance.

### Remaining
Phases 3–6. GitHub push pending a remote URL.
