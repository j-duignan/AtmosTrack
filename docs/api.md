# API (Phase 2)

All units are metric (°C, km/h, hPa, mm, %). Timestamps are UTC. Errors are RFC 7807 `ProblemDetails`.

| Endpoint | Query | Success | Errors |
|---|---|---|---|
| `GET /api/weather/current` | `lat` (-90..90), `lon` (-180..180), both required | `CurrentWeatherDto` | 400 invalid, 503 upstream down |
| `GET /api/weather/forecast` | same | `ForecastDto`: 48 hourly points + 7 daily points, with `issuedAtUtc` | 400, 503 |
| `GET /api/locations/search` | `q` (2–100 chars, required), `count` (1–20, default 10) | list of `GeoLocationDto` (empty list if no match) | 400, 429 (30/min/IP), 503 |

Not yet implemented: `/api/weather/history`, `/api/analytics/*`, `/api/alerts`.

## Design
- `IWeatherService` / `IGeocodingService` (Core) return `Result<T>`; expected failures never throw into controllers.
- `OpenMeteoWeatherService` / `OpenMeteoGeocodingService` (Infrastructure) are typed `HttpClient`s with the standard resilience handler (retry, circuit breaker, timeouts).
- `CachedWeatherService` / `CachedGeocodingService` decorate them with `IMemoryCache`. Coordinates are rounded to 2 dp for keys. Only successes are cached (current 10 min, forecast 30 min, geocoding 24 h; configurable under `OpenMeteo` in appsettings).
- Requests use `timeformat=unixtime` so all times are unambiguous UTC.

## Saved locations (Phase 4, requires sign-in)

| Endpoint | Body | Success | Errors |
|---|---|---|---|
| `GET /api/locations` | – | list of `SavedLocationDto` (own locations only) | 401 |
| `POST /api/locations` | `{name, country?, region?, latitude, longitude, timezone?}` + `X-CSRF-TOKEN` header | 201 `SavedLocationDto`; also stores a first observation and forecast (best effort) | 400 invalid / missing CSRF, 401, 409 already saved or limit (20) reached |
| `DELETE /api/locations/{id}` | `X-CSRF-TOKEN` header | 204 | 400 missing CSRF, 401, 404 unknown **or not yours** |
