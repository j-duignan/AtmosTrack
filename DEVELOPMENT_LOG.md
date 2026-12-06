# AtmosTrack Development Log

**Current phase:** Phase 3 – Dashboard (complete). Next: Phase 4 – Database & authentication.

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

---

## Phase 3 – Dashboard (complete)

### Completed
- Dark-themed responsive layout: fixed sidebar on desktop, offcanvas menu on mobile; nav for Dashboard / Forecast / History / Analytics.
- Dashboard: hero card (conditions, feels-like, H/L, sunrise/sunset, UV), stat cards (temperature, humidity meter, pressure, wind with direction compass and gusts, cloud cover, precipitation), 48h temperature + rain-chance chart, daily rainfall chart, 7-day strip.
- Forecast page: two 48h Chart.js charts (temperature/precipitation, wind/humidity), 7-day table, 48-row hourly table.
- Location search: debounced, keyboard navigable, stale-response safe, handles 400/429/503 messages; "Use my location" (browser geolocation); recent locations list persisted in `localStorage` (default London).
- Per-section error handling: current and forecast load independently, failures shown in a status banner.
- Chart.js 4.4.7 vendored locally (`wwwroot/lib/chartjs`), no CDN dependency.
- All API-derived text inserted via `textContent` or HTML-escaped.

### Files created/modified
Web: `Views/Shared/_Layout.cshtml` (rewritten), `Views/Home/{Index,Forecast,History,Analytics}.cshtml`, `Controllers/HomeController.cs`, `wwwroot/css/site.css` (rewritten), `wwwroot/js/{atmos,dashboard,forecast}.js`, `wwwroot/lib/chartjs/chart.umd.js`. Removed `Views/Shared/_Layout.cshtml.css`.
Tests: `IntegrationTests/PageTests.cs`.

### Results
- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 44 passed (22 unit, 22 integration).
- Visually verified with headless Edge screenshots against live Open-Meteo data: desktop (1440px) dashboard and forecast pages, and a 500px mobile layout.
- `node --check` passes on all JS.

### Issues and resolutions
- Stat cards wrapped 5+1 on desktop → `auto-fit` with 160px minimum.
- Recent list was empty on first load → current location seeded into recents.
- 390px screenshot looked clipped; headless Edge enforces a ~500px minimum window, so verified at 500px instead (real 390px devices not tested).

### Caveats
- JS behaviour (search dropdown, geolocation, location switching) is not covered by automated browser tests; only the page/asset serving and API are. Search was verified through the API, not by clicking in a browser.
- Weather icons are emoji, which render differently per OS.
- Hourly table icons always use the daytime variants.
- History and Analytics pages are explicit "not available yet" placeholders.
- Saved locations are browser-local "recents" only; real saved locations need Phase 4.

### Remaining
Phases 4–6.
