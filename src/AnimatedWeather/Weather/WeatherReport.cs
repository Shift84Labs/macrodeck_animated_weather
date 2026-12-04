using System.Globalization;

namespace AnimatedWeather.Weather;

internal enum TemperatureUnit
{
	Fahrenheit,
	Celsius,
}

internal sealed record CurrentWeather(double Temperature, int Code, bool IsDay);

internal sealed record DailyForecast(DateOnly Date, int Code, double High, double Low);

/// <summary>One fetch for one location and unit. Days[0] is the location's local today.</summary>
internal sealed record WeatherReport(CurrentWeather Current, IReadOnlyList<DailyForecast> Days, DateTimeOffset FetchedAt);

/// <summary>
/// A place picked in the widget settings. It is stored in the widget data as one string,
/// "latitude,longitude|display name", so a single choice input can hold it.
/// </summary>
internal sealed record WeatherLocation(double Latitude, double Longitude, string Name)
{
	internal string Encode() =>
		string.Create(CultureInfo.InvariantCulture, $"{Latitude:0.####},{Longitude:0.####}|{Name}");

	/// <summary>Widgets at nearly the same spot share one fetch: 0.01 degrees is about 1 km.</summary>
	internal string CacheKey(TemperatureUnit unit) =>
		string.Create(CultureInfo.InvariantCulture, $"{Latitude:0.00},{Longitude:0.00},{unit}");

	internal static WeatherLocation? Decode(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		var bar = value.IndexOf('|', StringComparison.Ordinal);
		var coordinates = bar < 0 ? value : value[..bar];
		var name = bar < 0 ? "" : value[(bar + 1)..].Trim();
		if (!TryParseCoordinates(coordinates, out var latitude, out var longitude))
		{
			return null;
		}

		return new WeatherLocation(latitude, longitude, name.Length > 0 ? name : FormatCoordinates(latitude, longitude));
	}

	/// <summary>Accepts "52.52, 13.41" or "52.52 13.41", so a typed position works without a search.</summary>
	internal static bool TryParseCoordinates(string text, out double latitude, out double longitude)
	{
		latitude = longitude = 0;
		var parts = text.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		return parts.Length == 2
			&& double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out latitude)
			&& double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out longitude)
			&& latitude is >= -90 and <= 90
			&& longitude is >= -180 and <= 180;
	}

	internal static string FormatCoordinates(double latitude, double longitude) =>
		string.Create(CultureInfo.InvariantCulture, $"{latitude:0.####}, {longitude:0.####}");
}
