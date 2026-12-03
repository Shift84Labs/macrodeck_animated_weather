# Weather data (Stage 3)

Findings from the Macro Deck 3.1.0 SDK and host source, and the Open-Meteo API, as of 2026-12-03.

## Acronym key

| Acronym | Meaning |
| --- | --- |
| API | Application programming interface |
| CC BY | Creative Commons Attribution license |
| HTTPS | HTTP over TLS |
| SDK | Software development kit |
| TLS | Transport Layer Security |
| WMO | World Meteorological Organization |

## What the SDK allows

| Question | Answer | Source |
| --- | --- | --- |
| Can a plugin read the built-in `weather_*` variables? | Yes. `context.UserVariables.ReadInContextAsync(name, new UserVariableContext())` reads any integration's variable by name, live. Statuses, not exceptions, for missing or unavailable values. | `sdk/src/MacroDeck.Sdk/Variables/IUserVariableApi.cs` (v3.1.0) |
| Can it use `context.Variables`? | No. `IVariableApi` is scoped to the plugin's own variables; history windows on another integration's variable throw `NotOwned`. | `IVariableApi.cs`, `features/variables.md` |
| Can it read the built-in Weather stations or their forecast? | No. `MacroDeck.Sdk.Weather` only lets a plugin provide stations (`IWeatherProvider`) to Macro Deck; there is no consumer API. | `features/weather.md`, `IWeatherProviderApi.cs` |
| Variable names | `weather_temperature`, `weather_apparent_temperature`, `weather_condition`, `weather_high`, `weather_low`, `weather_is_day`, each refreshed every 10 min, one global location. | `host/.../Weather/WeatherIntegration.cs` |
| Where the built-in gets its data | Open-Meteo, `https://api.open-meteo.com/v1/forecast`, 7 forecast days, plus Open-Meteo geocoding for the location search. | `host/.../Weather/Protocol/OpenMeteoClient.cs` |
| Are condition names WMO codes? | Yes, grouped: 0 Clear, 1 MainlyClear, 2 PartlyCloudy, 3 Overcast, 45/48 Fog, 51/53/55 Drizzle, 56/57/66/67 FreezingRain, 61/63/65 Rain, 71/73/75 Snow, 77 SnowGrains, 80/81/82 RainShowers, 85/86 SnowShowers, 95/96/99 Thunderstorm, other Unknown. Intensity (light, moderate, heavy) and hail are dropped. | `host/.../Weather/Protocol/WmoWeatherCodes.cs` |

## Open-Meteo

- One request returns current temperature, feels-like, WMO code and is-day flag, plus up to 16 days of code, high
  and low. No API key. Current conditions update in 15 min steps (`"interval": 900`).
- Verified with a live call (documentation example location, Berlin), 2026-12-03: 200, JSON, `X-RateLimit-Limit: 600`
  per 60 s window.
- Terms (https://open-meteo.com/en/terms): free tier is for non-commercial use, under 10,000 calls per day, 5,000
  per hour, 600 per minute. Data is CC BY 4.0: attribution to Open-Meteo is required.
- A free plugin where each user's own install makes its own requests is non-commercial use. At one request per
  location every 15 min, a user with three locations makes 288 calls a day.

## WMO code map

Scene: which sky animation plays. Icon: which Meteocons icon (all verified present in Meteocons v3).

| WMO | Meaning | Scene | Icon (day) | Icon (night) |
| --- | --- | --- | --- | --- |
| 0 | Clear sky | clear | clear-day | clear-night |
| 1 | Mainly clear | mainly_clear | mostly-clear-day | mostly-clear-night |
| 2 | Partly cloudy | partly_cloudy | partly-cloudy-day | partly-cloudy-night |
| 3 | Overcast | overcast | overcast-day | overcast-night |
| 45 | Fog | fog | fog-day | fog-night |
| 48 | Depositing rime fog | fog | fog-day | fog-night |
| 51, 53 | Drizzle, light or moderate | drizzle | overcast-day-drizzle | overcast-night-drizzle |
| 55 | Drizzle, dense | drizzle | drizzle | drizzle |
| 56, 57 | Freezing drizzle | drizzle | sleet | sleet |
| 61, 63 | Rain, slight or moderate | rain | overcast-day-rain | overcast-night-rain |
| 65 | Rain, heavy | rain | extreme-rain | extreme-rain |
| 66, 67 | Freezing rain | rain | sleet | sleet |
| 71, 73 | Snow, slight or moderate | snow | snow | snow |
| 75 | Snow, heavy | snow | extreme-snow | extreme-snow |
| 77 | Snow grains | snow | snowflake | snowflake |
| 80, 81 | Rain showers | rain | partly-cloudy-day-rain | partly-cloudy-night-rain |
| 82 | Rain showers, violent | rain | extreme-rain | extreme-rain |
| 85, 86 | Snow showers | snow | partly-cloudy-day-snow | partly-cloudy-night-snow |
| 95 | Thunderstorm | thunderstorm | thunderstorms-day-rain | thunderstorms-night-rain |
| 96, 99 | Thunderstorm with hail | thunderstorm | thunderstorms-day-hail | thunderstorms-night-hail |
| any other | Unknown | plain sky (no effects) | not-available | not-available |

Every scene has a day and a night variant (9 scenes x 2, plus the plain fallback sky).

## Polling and caching (both options)

- One fetch per distinct location and unit set, shared by every widget showing it, at most every 15 min, aligned
  to Open-Meteo's 15 min update steps.
- Keep the last good result in memory and persist it to integration storage, so a Macro Deck restart redraws at
  once from cache, then refreshes. On failure keep showing it with its age, and back off.
- Requests use Macro Deck's configured User-Agent (`context.Http`). No other outbound traffic.
