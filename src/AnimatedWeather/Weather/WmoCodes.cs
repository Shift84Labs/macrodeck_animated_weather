namespace AnimatedWeather.Weather;

internal enum WeatherCondition
{
	Clear,
	MainlyClear,
	PartlyCloudy,
	Overcast,
	Fog,
	Drizzle,
	FreezingDrizzle,
	Rain,
	HeavyRain,
	FreezingRain,
	Snow,
	HeavySnow,
	SnowGrains,
	Showers,
	HeavyShowers,
	SnowShowers,
	Thunderstorm,
	ThunderstormHail,
	Unknown,
}

/// <summary>
/// The art for one condition. <see cref="Scene"/> names a baked sky in Art/scenes and <see cref="Icon"/> a
/// baked Meteocons icon in Art/icons, where "{dn}" stands for "day" or "night".
/// </summary>
internal sealed record ConditionArt(WeatherCondition Condition, string Scene, string Icon)
{
	internal string SceneFor(bool isDay) => $"{Scene}_{DayOrNight(isDay)}";

	internal string IconFor(bool isDay) => Icon.Replace("{dn}", DayOrNight(isDay), StringComparison.Ordinal);

	private static string DayOrNight(bool isDay) => isDay ? "day" : "night";
}

/// <summary>WMO weather interpretation codes as Open-Meteo reports them. docs/weather_data.md holds the table.</summary>
internal static class WmoCodes
{
	internal static readonly ConditionArt Unknown = new(WeatherCondition.Unknown, "plain", "not_available");

	private static readonly Dictionary<int, ConditionArt> _map = Build();

	internal static ConditionArt Map(int code) => _map.GetValueOrDefault(code, Unknown);

	private static Dictionary<int, ConditionArt> Build()
	{
		var map = new Dictionary<int, ConditionArt>();
		void Add(ConditionArt art, params int[] codes)
		{
			foreach (var code in codes)
			{
				map[code] = art;
			}
		}

		Add(new(WeatherCondition.Clear, "clear", "clear_{dn}"), 0);
		Add(new(WeatherCondition.MainlyClear, "mainly_clear", "mostly_clear_{dn}"), 1);
		Add(new(WeatherCondition.PartlyCloudy, "partly_cloudy", "partly_cloudy_{dn}"), 2);
		Add(new(WeatherCondition.Overcast, "overcast", "overcast_{dn}"), 3);
		Add(new(WeatherCondition.Fog, "fog", "fog_{dn}"), 45, 48);
		Add(new(WeatherCondition.Drizzle, "drizzle", "overcast_{dn}_drizzle"), 51, 53);
		Add(new(WeatherCondition.Drizzle, "drizzle", "drizzle"), 55);
		Add(new(WeatherCondition.FreezingDrizzle, "drizzle", "sleet"), 56, 57);
		Add(new(WeatherCondition.Rain, "rain", "overcast_{dn}_rain"), 61, 63);
		Add(new(WeatherCondition.HeavyRain, "rain", "extreme_rain"), 65);
		Add(new(WeatherCondition.FreezingRain, "rain", "sleet"), 66, 67);
		Add(new(WeatherCondition.Snow, "snow", "snow"), 71, 73);
		Add(new(WeatherCondition.HeavySnow, "snow", "extreme_snow"), 75);
		Add(new(WeatherCondition.SnowGrains, "snow", "snowflake"), 77);
		Add(new(WeatherCondition.Showers, "rain", "partly_cloudy_{dn}_rain"), 80, 81);
		Add(new(WeatherCondition.HeavyShowers, "rain", "extreme_rain"), 82);
		Add(new(WeatherCondition.SnowShowers, "snow", "partly_cloudy_{dn}_snow"), 85, 86);
		Add(new(WeatherCondition.Thunderstorm, "storm", "thunderstorms_{dn}_rain"), 95);
		Add(new(WeatherCondition.ThunderstormHail, "storm", "thunderstorms_{dn}_hail"), 96, 99);
		return map;
	}
}
