using System.Text.Json;
using AnimatedWeather.Weather;

namespace AnimatedWeather.Widget;

/// <summary>A widget's stored data, read leniently so a hand-edited JSON value never breaks the tile.</summary>
internal sealed record WidgetSettings(WeatherLocation? Location, TemperatureUnit Unit, int ForecastDays, bool Animate)
{
	internal const string LocationKey = "location";
	internal const string UnitsKey = "units";
	internal const string ForecastDaysKey = "forecast_days";
	internal const string AnimateKey = "animate";
	internal const string Fahrenheit = "fahrenheit";
	internal const string Celsius = "celsius";
	internal const int MaxForecastDays = 7;
	internal const int DefaultForecastDays = 5;

	internal const string DefaultData = """{"units":"fahrenheit","forecast_days":5,"animate":true}""";

	internal const string DataSchema = """
		{
		  "type": "object",
		  "properties": {
			"location": { "type": "string", "maxLength": 300 },
			"units": { "type": "string", "enum": ["fahrenheit", "celsius"] },
			"forecast_days": { "type": "number", "minimum": 0, "maximum": 7 },
			"animate": { "type": "boolean" },
			"border": { "type": "object" }
		  }
		}
		""";

	internal static readonly WidgetSettings Default = new(null, TemperatureUnit.Fahrenheit, DefaultForecastDays, true);

	internal static WidgetSettings Read(JsonElement data)
	{
		if (data.ValueKind != JsonValueKind.Object)
		{
			return Default;
		}

		var location = data.TryGetProperty(LocationKey, out var place) && place.ValueKind == JsonValueKind.String
			? WeatherLocation.Decode(place.GetString())
			: null;
		var unit = data.TryGetProperty(UnitsKey, out var units) && units.ValueKind == JsonValueKind.String && units.GetString() == Celsius
			? TemperatureUnit.Celsius
			: TemperatureUnit.Fahrenheit;
		var days = data.TryGetProperty(ForecastDaysKey, out var count) && count.ValueKind == JsonValueKind.Number && count.TryGetDouble(out var value)
			? (int)Math.Clamp(Math.Round(value), 0, MaxForecastDays)
			: DefaultForecastDays;
		var animate = !data.TryGetProperty(AnimateKey, out var motion) || motion.ValueKind != JsonValueKind.False;
		return new WidgetSettings(location, unit, days, animate);
	}
}
