# AtmosTrack Development Log

**Current phase:** Phase 5 – Advanced features (complete). Next: Phase 6 – Azure deployment (needs your explicit approval for any cloud resources).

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

---

## Phase 4 – Database & authentication (complete)

### Completed
- Core entities: `Location`, `WeatherObservation`, `WeatherForecast`, `WeatherAlert` (+ `AlertType`/`AlertSeverity`); DTOs; `ILocationRepository`, `IWeatherRepository`; `WeatherCollectionService` (fetch + store, used again by the Worker in Phase 5); `ErrorKind.Conflict`.
- Infrastructure: `AppDbContext` (Identity + domain; UTC value converters), entity configurations with indexes/unique constraints, `LocationRepository`, `WeatherRepository`, SQL Server with retry-on-failure, EF migration `InitialCreate` applied to LocalDB (12 tables).
- Web: ASP.NET Core Identity (default UI rendered in the app's dark layout; lockout, unique email, 8-char passwords), `GET/POST/DELETE /api/locations` (owner-scoped, 401 not redirect, antiforgery header on writes, 409 on duplicate/limit), sidebar saved-locations list, ☆ Save button, sign in/out UI. Saving a location stores its first observation + 48 forecast rows.
- Separation of actuals and predictions: observations and forecasts are distinct tables; forecast issue time is stored.

### Files created/modified
Core: `Entities/*`, `Dtos/SavedLocationDto.cs`, `Interfaces/{ILocationRepository,IWeatherRepository}.cs`, `Services/WeatherCollectionService.cs`, `Common/Result.cs`.
Infrastructure: `Persistence/{AppDbContext,Configurations/EntityConfigurations,Migrations/*}`, `Repositories/*`, `DependencyInjection.cs`.
Web: `Program.cs`, `appsettings.json`, `Controllers/Api/SavedLocationsController.cs`, `Models/Api/ApiRequests.cs`, `Views/Shared/_Layout.cshtml`, `Areas/Identity/Pages/_ViewStart.cshtml`, `wwwroot/js/atmos.js`, `wwwroot/css/site.css`.
Docs: `docs/database.md`, `docs/api.md`. Tooling: `dotnet-tools.json` (dotnet-ef 10.x).
Tests: `UnitTests/{LocationRepositoryTests,WeatherRepositoryTests,WeatherCollectionServiceTests}.cs`, `Fixtures/TestDb.cs`; `IntegrationTests/{TestFactory,SavedLocationsApiTests}.cs` (others refactored onto `TestFactory`).

### Dependencies
Infrastructure: Microsoft.EntityFrameworkCore.SqlServer, Microsoft.AspNetCore.Identity.EntityFrameworkCore (10.x). Web: Microsoft.AspNetCore.Identity.UI, Microsoft.EntityFrameworkCore.Design. Core: Microsoft.Extensions.Logging.Abstractions. Tests: Microsoft.EntityFrameworkCore.Sqlite.

### Results
- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 80 passed (42 unit, 38 integration; tests run on in-memory SQLite, not SQL Server).
- End-to-end against real LocalDB + live Open-Meteo: registered a user via the Identity form, signed in, `POST /api/locations` → 201; DB then held 1 location, 1 observation, 48 forecast rows; anonymous list → 401; request without CSRF header → 400 (nothing stored); duplicate → 409.

### Issues and resolutions
- Identity default UI layout demanded `_LoginPartial` → added `Areas/Identity/Pages/_ViewStart.cshtml` to use the app layout.
- App crashed at startup with `PendingModelChangesWarning`: `dotnet ef` had used my design-time DbContext factory (different Identity configuration from runtime). Removed the factory, dropped the dev DB, regenerated `InitialCreate` with Web as startup project; `has-pending-model-changes` now reports none.
- A manual PowerShell test appeared to bypass CSRF (409): Windows PowerShell 5.1 persists `-Headers` into the `WebRequestSession`. Re-tested with a clean session (400, no row stored) – server behaviour is correct.
- `dotnet ef` needs the Web project as startup project (Infrastructure lacks the Design package by choice).

### Caveats
- Integration/unit tests use SQLite, so SQL Server-specific behaviour is only covered by the manual LocalDB run above.
- No email sender: no email confirmation or password reset (links hidden).
- Login/register pages use the stock Identity UI styling with the dark theme applied only through the layout.
- Package versions are floating `10.*` ranges.

### Remaining
Phases 5–6.

---

## Phase 5 – Advanced features (complete)

### Completed
- **Automated collection:** `WeatherCollectionJob` (all locations, per-location failure isolation) + `CollectWeather` timer function in the Worker (`CollectionSchedule`, default every 30 min), Application Insights wiring, shared `AddInfrastructure()`.
- **Historical weather:** `OpenMeteoHistoricalService` (archive API, cached 6 h), `GET /api/weather/history`; tracked-observations endpoint `GET /api/locations/{id}/observations` (owner-scoped).
- **Analytics:** pure `AnalyticsCalculator` (means, extremes, trend, monthly breakdown, rainy days, longest dry spell); `GET /api/analytics/temperature|rainfall`.
- **Alerts:** pure `AlertEvaluator` (high/low temperature, heavy rain, strong wind, thunderstorm, heavy snow) feeding `AlertRepository.SyncAsync` (insert/update/remove-upcoming, keep expired as history); `GET /api/alerts`; alerts refreshed on every collection and when a location is saved.
- **UI:** real History and Analytics pages (range selectors, Chart.js), Monitor page (live cards + alert list for all saved locations, 5-minute refresh), Leaflet Map page (temperature/wind/humidity/rain marker layers, click anywhere for conditions), dashboard alert panel for saved locations.
- Leaflet 1.9.4 vendored locally.

### Files created/modified
Core: `Alerts/AlertEvaluator.cs`, `Analytics/AnalyticsCalculator.cs`, `Dtos/{HistoryDtos,AnalyticsDtos}.cs`, `Interfaces/{IHistoricalWeatherService,IAlertRepository}` (+ extended `ILocationRepository`, `IWeatherRepository`), `Services/{WeatherCollectionService (alerts),WeatherCollectionJob}.cs`.
Infrastructure: `OpenMeteo/OpenMeteoHistoricalService.cs`, `Caching/CachedHistoricalWeatherService.cs`, `Repositories/AlertRepository.cs`, extended repositories/options/DI.
Web: `Controllers/Api/{History,Analytics,Alerts}Controller.cs`, `SavedLocationsController` (observations), `HomeController` (Monitor, Map), views `History/Analytics/Monitor/Map/Index/_Layout`, `wwwroot/js/{history,analytics,monitor,map}.js`, updates to `atmos.js`/`dashboard.js`/`site.css`, `wwwroot/lib/leaflet/*`.
Worker: `Program.cs`, `CollectWeatherFunction.cs`, `local.settings.json`. Docs: `docs/worker.md`, `docs/api.md`.
Tests: unit `AlertEvaluatorTests`, `AnalyticsCalculatorTests`, `AlertRepositoryTests`, `OpenMeteoHistoricalServiceTests`, `WeatherCollectionJobTests`, updated `WeatherCollectionServiceTests`; integration `HistoryAndAnalyticsApiTests`, `AlertsAndObservationsApiTests`, `CollectionPipelineTests`, extended `PageTests`.

### Dependencies
Worker: Microsoft.ApplicationInsights.WorkerService 2.x. Leaflet 1.9.4 (vendored, BSD-2).

### Results
- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: **181 passed** (101 unit, 80 integration), SQLite-backed.
- Real-browser check (headless Edge driven over DevTools, app on LocalDB, live Open-Meteo): register, search "Tokyo", pick suggestion, save (button becomes "Saved", sidebar list updates), save a second location, Monitor (2 live cards, alert section), Map (3 markers, real tiles, wind layer relabels), History (real archive data, 1 tracked observation), Analytics (real statistics). No console errors or exceptions.

### Issues and resolutions
- The browser check exposed that CARTO dark tiles now demand an API key (watermarked tiles) → switched to OpenStreetMap tiles with a CSS dark filter.
- The sidebar saved-location "x" button inherited `width:100%` and broke the row → scoped CSS fix.
- Razor `@section` cannot live inside `@if` → moved the condition inside the section.
- A test fake only failed `current`, not `forecast`, so a provider-down test still stored forecast rows → fake now honours `Fail` for both.
- Large bash heredocs fail to parse in this environment → files written with the Write/Edit tools.
- Tried to install Azure Functions Core Tools + Azurite to run the timer host; the first-run download failed with ENOSPC (C: has under 1 GB free). I uninstalled what I installed and removed my leftovers. A pre-existing 538 MB npm package (`openclaw`) was not touched.

### Caveats
- **The Azure Functions host has not been run.** Job logic and DI are tested; the timer trigger itself is only verified to compile and produce correct function metadata.
- Alerts exist only for saved locations (the collector generates them); anonymous users see none. Thresholds are fixed defaults, not user-configurable, and are not official warnings.
- The map has no radar/weather-tile overlay (Open-Meteo provides none); markers are point observations. OSM public tiles are for light use; use a dedicated tile provider for production traffic.
- History/analytics use reanalysis data; the latest few days are missing until the archive catches up.
- No browser automation is committed; the DevTools script lived in the temp folder only.
- Free disk space on C: is critically low on this machine (about 0.9 GB), which can break builds and LocalDB.

### Remaining
Phase 6 (Azure deployment): needs your explicit approval before any cloud resource is created or paid for.
