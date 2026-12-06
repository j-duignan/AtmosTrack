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

## History, analytics, alerts (Phase 5)

All units metric. Dates are UTC calendar dates. History/analytics come from the Open-Meteo Historical Weather API (cached 6 h).

| Endpoint | Query | Success | Errors |
|---|---|---|---|
| `GET /api/weather/history` | `lat`, `lon` required; `from`, `to` (`yyyy-MM-dd`; default last 30 days ending yesterday; max 731 days, not before 1940, `to` not in the future) | list of `HistoricalDailyDto` (max/min/mean temp, precipitation sum, max wind; recent unpublished days have nulls) | 400, 503 |
| `GET /api/analytics/temperature` | `lat`, `lon` required; `days` 7-730 (default 90, ending yesterday) | `TemperatureAnalyticsDto`: mean, mean high/low, warmest/coldest day, trend in degC per 30 days (needs 14+ days), monthly breakdown, daily series | 400, 503 |
| `GET /api/analytics/rainfall` | same | `RainfallAnalyticsDto`: total, mean per day, rainy days (1 mm or more), wettest day, longest dry spell, monthly breakdown, daily series | 400, 503 |
| `GET /api/alerts` *(sign-in)* | `locationId?` | active/upcoming `AlertDto`s for the caller's locations, most severe first | 401 |
| `GET /api/locations/{id}/observations` *(sign-in)* | `from`, `to` (UTC; default last 7 days; max window 31 days) | tracked `ObservationDto`s, oldest first, max 2000 rows | 400, 401, 404 unknown **or not yours** |

### Alert rules (`AlertEvaluator`, thresholds in `AlertThresholds.Default`)
Derived from each fresh forecast for a saved location (by the collector, and immediately when a location is saved). One alert per type per local day; severity Advisory / Warning / Severe.

| Type | Advisory | Warning | Severe |
|---|---|---|---|
| High temperature (daily max) | 30 degC or more | 35 or more | 40 or more |
| Low temperature (daily min) | -5 degC or less | -15 or less | -25 or less |
| Heavy rain (daily total) | 25 mm or more | 50 or more | 100 or more |
| Strong wind (daily max) | 50 km/h or more | 75 or more | 100 or more |
| Thunderstorm (hourly code 95/96/99) | code 95 | code 96/99 (hail) | - |
| Heavy snow (daily code 75/86) | yes | - | - |

Alerts mirror the latest forecast: re-evaluation updates changed alerts and removes upcoming ones the forecast no longer supports. Expired alerts stay in the table as history. These are AtmosTrack's own thresholds, **not** official weather warnings.
