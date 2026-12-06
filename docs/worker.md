# Worker (Azure Functions, isolated)

`src/AtmosTrack.Worker` hosts one timer function, `CollectWeather`, which runs `IWeatherCollectionJob`:

1. list every saved location (all users),
2. for each: fetch current weather + 48 h/7-day forecast from Open-Meteo, store the observation and hourly forecast rows (deduplicated), and re-derive that location's alerts,
3. isolate failures per location; if any location failed the invocation is marked failed so it shows up in Application Insights.

Schedule: app setting `CollectionSchedule` (NCRONTAB, six fields). Default `0 */30 * * * *` (every 30 minutes). Open-Meteo updates "current" in 15-minute steps, so 30 minutes gives a regular but modest history.

Configuration (local: `local.settings.json`; Azure: app settings / Key Vault references):

| Setting | Purpose |
|---|---|
| `AzureWebJobsStorage` | Timer lease storage (`UseDevelopmentStorage=true` with Azurite locally) |
| `FUNCTIONS_WORKER_RUNTIME` | `dotnet-isolated` |
| `CollectionSchedule` | NCRONTAB schedule |
| `ConnectionStrings__DefaultConnection` | SQL connection string (LocalDB placeholder locally; Azure SQL via managed identity/Key Vault in Phase 6) |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Optional telemetry |

The job composition is the same `AddInfrastructure()` the web app uses, so provider clients, caching and repositories are shared.

## Verification status
- `CollectionPipelineTests` build the Worker's service graph (scope validation on), run the job against in-memory SQLite with a fake weather provider, and check storage, idempotent re-runs and failure reporting.
- The Functions host itself (the timer firing under `func start`) has **not** been run: Azure Functions Core Tools and Azurite are not installed here, and an attempt to install them failed because the system drive had under 1 GB free. The project builds and the generated `functions.metadata` contains the `CollectWeather` timer binding. Run it locally with Core Tools + Azurite before relying on it.
