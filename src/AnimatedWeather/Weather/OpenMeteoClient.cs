using System.Globalization;
using System.Text.Json;

namespace AnimatedWeather.Weather;

/// <summary>
/// The plugin's only outbound traffic: Open-Meteo's forecast and geocoding APIs over HTTPS. The named client
/// (see Program.cs) adds Macro Deck's User-Agent and a timeout.
/// </summary>
internal sealed class OpenMeteoClient(IHttpClientFactory httpClientFactory)
{
	internal const string HttpClientName = "open-meteo";
	/// <summary>Today plus seven days, so the widget can show up to seven days after today.</summary>
	internal const int ForecastDays = 8;
	private const int SearchResults = 8;

	internal async Task<WeatherReport> GetForecastAsync(WeatherLocation location, TemperatureUnit unit, CancellationToken cancellationToken)
	{
		using var client = httpClientFactory.CreateClient(HttpClientName);
		var json = await client.GetStringAsync(ForecastUrl(location, unit), cancellationToken).ConfigureAwait(false);
		return ParseForecast(json, DateTimeOffset.UtcNow);
	}

	internal async Task<IReadOnlyList<WeatherLocation>> SearchAsync(string query, string language, CancellationToken cancellationToken)
	{
		using var client = httpClientFactory.CreateClient(HttpClientName);
		var json = await client.GetStringAsync(SearchUrl(query, language), cancellationToken).ConfigureAwait(false);
		return ParseSearch(json);
	}

	internal static Uri ForecastUrl(WeatherLocation location, TemperatureUnit unit)
	{
		var latitude = location.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
		var longitude = location.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
		var units = unit == TemperatureUnit.Celsius ? "celsius" : "fahrenheit";
		return new Uri($"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}"
			+ "&current=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min"
			+ $"&timezone=auto&forecast_days={ForecastDays}&temperature_unit={units}");
	}

	internal static Uri SearchUrl(string query, string language) => new(
		$"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(query.Trim())}&count={SearchResults}"
		+ $"&language={SafeLanguage(language)}&format=json");

	internal static WeatherReport ParseForecast(string json, DateTimeOffset fetchedAt)
	{
		using var document = JsonDocument.Parse(json);
		var root = document.RootElement;
		var current = root.GetProperty("current");
		var now = new CurrentWeather(
			current.GetProperty("temperature_2m").GetDouble(),
			current.GetProperty("weather_code").GetInt32(),
			current.GetProperty("is_day").GetInt32() == 1);

		var days = new List<DailyForecast>(ForecastDays);
		if (root.TryGetProperty("daily", out var daily))
		{
			var dates = daily.GetProperty("time");
			var codes = daily.GetProperty("weather_code");
			var highs = daily.GetProperty("temperature_2m_max");
			var lows = daily.GetProperty("temperature_2m_min");
			for (var i = 0; i < dates.GetArrayLength(); i++)
			{
				// Open-Meteo sends null for a value it has no model data for; such a day is left out.
				if (codes[i].ValueKind != JsonValueKind.Number || highs[i].ValueKind != JsonValueKind.Number || lows[i].ValueKind != JsonValueKind.Number)
				{
					continue;
				}

				days.Add(new DailyForecast(
					DateOnly.ParseExact(dates[i].GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
					codes[i].GetInt32(),
					highs[i].GetDouble(),
					lows[i].GetDouble()));
			}
		}

		return new WeatherReport(now, days, fetchedAt);
	}

	internal static IReadOnlyList<WeatherLocation> ParseSearch(string json)
	{
		using var document = JsonDocument.Parse(json);
		if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
		{
			return [];
		}

		var places = new List<WeatherLocation>(results.GetArrayLength());
		foreach (var result in results.EnumerateArray())
		{
			var parts = new[] { Text(result, "name"), Text(result, "admin1"), Text(result, "country") }
				.Where(part => part.Length > 0)
				.Distinct(StringComparer.Ordinal);
			places.Add(new WeatherLocation(
				result.GetProperty("latitude").GetDouble(),
				result.GetProperty("longitude").GetDouble(),
				string.Join(", ", parts)));
		}

		return places;
	}

	private static string Text(JsonElement element, string name) =>
		element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()!.Trim() : "";

	private static string SafeLanguage(string language)
	{
		var code = language.Length >= 2 ? language[..2].ToLowerInvariant() : "";
		return code.Length == 2 && code.All(char.IsAsciiLetterLower) ? code : "en";
	}
}
