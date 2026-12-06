# Database

SQL Server (LocalDB in development, Azure SQL in production) via EF Core. Identity tables (`AspNet*`) come from ASP.NET Core Identity; `ApplicationUser` lives in Infrastructure so Core stays free of Identity.

| Table | Purpose | Key constraints |
|---|---|---|
| `Locations` | A place saved by one user | FK → user (cascade); **unique** (UserId, Latitude, Longitude); coordinates rounded to 4 dp |
| `WeatherObservations` | Actual measured conditions | FK → location (cascade); **unique** (LocationId, ObservedAtUtc) |
| `WeatherForecasts` | One predicted hour per row, never mixed with observations | FK → location (cascade); **unique** (LocationId, IssuedAtUtc, TargetTimeUtc); index (LocationId, TargetTimeUtc) |
| `WeatherAlerts` | Alerts per location (generated in Phase 5) | **unique** (LocationId, Type, StartsUtc); index (LocationId, ExpiresUtc) |

- All timestamps are UTC (`datetime2`); a value converter reads them back with `Kind=Utc`.
- `IssuedAtUtc` is the forecast's retrieval time truncated to the hour, so at most one forecast per location per hour is stored. Comparing rows with the same `TargetTimeUtc` but different `IssuedAtUtc` against the observation at that time gives forecast accuracy by lead time.
- Duplicate prevention is two-layered: repositories check first, and the unique indexes are the final arbiter (a concurrent-writer violation is treated as "already stored").
- Observations/forecasts belong to a user's `Location` row. If two users save the same place it is collected twice; accepted for simplicity.

## Migrations
Migrations live in `src/AtmosTrack.Infrastructure/Persistence/Migrations`. The Web project is the EF startup project (so the tools see the same Identity configuration as runtime).

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/AtmosTrack.Infrastructure --startup-project src/AtmosTrack.Web --output-dir Persistence/Migrations
dotnet ef database update --project src/AtmosTrack.Infrastructure --startup-project src/AtmosTrack.Web
```

In `Development` the web app applies pending migrations at startup (SQL Server only). In production apply them explicitly (e.g. `dotnet ef migrations script --idempotent` in the deployment pipeline).

The connection string is `ConnectionStrings:DefaultConnection` (LocalDB by default in `appsettings.json`). Override with the environment variable `ConnectionStrings__DefaultConnection`; never commit production credentials.

## Authentication and API security
- Identity cookie auth; passwords min 8 chars with digit/upper/lower; 5 failed attempts lock the account for 10 minutes; unique emails.
- Email confirmation and password reset are **not** enabled (no email sender is configured).
- `/api/*` returns 401/403 instead of redirecting to the login page.
- State-changing locations endpoints require an antiforgery token in the `X-CSRF-TOKEN` header (exposed via the page's `csrf-token` meta tag), on top of `SameSite=Lax` cookies.
- Users only ever see/delete their own locations; another user's id returns 404.
