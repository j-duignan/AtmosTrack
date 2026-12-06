# API (Phase 2)

All units are metric (°C, km/h, hPa, mm, %). Timestamps are UTC. Errors are RFC 7807 `ProblemDetails`.

| Endpoint | Query | Success | Errors |
|---|---|---|---|
| `GET /api/weather/current` | `lat` (-90..90), `lon` (-180..180), both required | `CurrentWeatherDto` | 400 invalid, 503 upstream down |
| `GET /api/weather/forecast` | same | `ForecastDto`: 48 hourly points + 7 daily points, with `issuedAtUtc` | 400, 503 |
| `GET /api/locations/search` | `q` (2–100 chars, required), `count` (1–20, default 10) | list of `GeoLocationDto` (empty list if no match) | 400, 429 (30/min/IP), 503 |

Not yet implemented: `/api/weather/history`, `/api/locations` (GET/POST/DELETE), `/api/analytics/*`, `/api/alerts`.

## Design
- `IWeatherService` / `IGeocodingService` (Core) return `Result<T>`; expected failures never throw into controllers.
- `OpenMeteoWeatherService` / `OpenMeteoGeocodingService` (Infrastructure) are typed `HttpClient`s with the standard resilience handler (retry, circuit breaker, timeouts).
- `CachedWeatherService` / `CachedGeocodingService` decorate them with `IMemoryCache`. Coordinates are rounded to 2 dp for keys. Only successes are cached (current 10 min, forecast 30 min, geocoding 24 h; configurable under `OpenMeteo` in appsettings).
- Requests use `timeformat=unixtime` so all times are unambiguous UTC.
