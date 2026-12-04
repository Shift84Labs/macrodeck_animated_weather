using System.Globalization;
using AnimatedWeather.Weather;
using MacroDeck.Localization;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Model.Resources;

namespace AnimatedWeather.Widget;

internal static class ArtNames
{
	internal const string Square = "768x768";
	internal const string Wide = "1024x512";
	private const string PlainDay = "plain_day";

	internal static string Scene(WeatherReport? report, string shape, bool animate)
	{
		var scene = report is null ? PlainDay : WmoCodes.Map(report.Current.Code).SceneFor(report.Current.IsDay);
		return $"scenes/{scene}_{shape}{Still(animate)}";
	}

	internal static string CurrentIcon(WeatherReport report, bool animate) =>
		$"icons/{WmoCodes.Map(report.Current.Code).IconFor(report.Current.IsDay)}{Still(animate)}";

	/// <summary>Forecast days always use still icons: a row of moving icons is busy and costs quota.</summary>
	internal static string DayIcon(DailyForecast day) => $"icons/{WmoCodes.Map(day.Code).IconFor(isDay: true)}_still";

	/// <summary>Everything a widget may draw for this report: both scene shapes, since the client picks the layout.</summary>
	internal static IEnumerable<string> For(WeatherReport? report, WidgetSettings settings)
	{
		yield return Scene(report, Square, settings.Animate);
		yield return Scene(report, Wide, settings.Animate);
		if (report is null)
		{
			yield break;
		}

		yield return CurrentIcon(report, settings.Animate);
		foreach (var day in report.Days.Skip(1).Take(settings.ForecastDays))
		{
			yield return DayIcon(day);
		}
	}

	private static string Still(bool animate) => animate ? "" : "_still";
}

/// <summary>
/// What a weather tile reads while it renders. Every member is evaluated inside the view's reactive
/// lambdas, so reading <see cref="Report"/> or an art handle there subscribes the tile to its changes.
/// </summary>
internal sealed class WeatherViewModel(
	Func<WeatherReport?> report,
	Func<bool> failing,
	Func<DateTimeOffset> now,
	WidgetSettings settings,
	CultureInfo culture,
	Func<string, UiResource?> art)
{
	private static readonly TimeSpan _staleAfter = TimeSpan.FromMinutes(30);

	/// <summary>The last picture each slot showed, kept while the next one is still uploading.</summary>
	private readonly Dictionary<string, UiResource> _lastShown = new(StringComparer.Ordinal);

	internal WidgetSettings Settings => settings;

	internal WeatherReport? Report => report();

	internal bool IsUnknown => report() is { } current && WmoCodes.Map(current.Current.Code).Condition == WeatherCondition.Unknown;

	internal UiValue<UiResource> Scene(bool wide) =>
		Show(wide ? "scene_wide" : "scene_square", ArtNames.Scene(report(), wide ? ArtNames.Wide : ArtNames.Square, settings.Animate));

	internal UiValue<UiResource> CurrentIcon() =>
		report() is { } current ? Show("icon", ArtNames.CurrentIcon(current, settings.Animate)) : UiValue.None<UiResource>();

	internal UiValue<UiResource> DayIcon(int index) =>
		Day(index) is { } day ? Show($"day_{index}", ArtNames.DayIcon(day)) : UiValue.None<UiResource>();

	/// <summary>Index 1 is tomorrow; today is the headline.</summary>
	internal DailyForecast? Day(int index) => report() is { } current && index < current.Days.Count ? current.Days[index] : null;

	internal string Temperature() => report() is { } current ? Degrees(current.Current.Temperature) : "--°";

	internal LocalizedString Headline()
	{
		if (settings.Location is null)
		{
			return Strings.Status.SetLocation();
		}

		if (report() is not { } current)
		{
			return failing() ? Strings.Status.Unavailable() : Strings.Status.Loading();
		}

		return ConditionText(WmoCodes.Map(current.Current.Code).Condition);
	}

	internal string HighLow() => Day(0) is { } today ? $"{Degrees(today.High)} / {Degrees(today.Low)}" : "";

	internal string DayName(int index) =>
		Day(index) is { } day ? culture.DateTimeFormat.GetAbbreviatedDayName(day.Date.DayOfWeek) : "";

	internal string DayHighLow(int index) => Day(index) is { } day ? $"{Degrees(day.High)} {Degrees(day.Low)}" : "";

	/// <summary>Shown only once the data is old, so an outage is visible without cluttering a healthy tile.</summary>
	internal UiText Age()
	{
		if (report() is not { } current)
		{
			return UiText.None();
		}

		var age = now() - current.FetchedAt;
		if (age < _staleAfter)
		{
			return UiText.None();
		}

		return UiText.Of(age.TotalHours < 1 ? Strings.Status.MinutesAgo(Count(age.TotalMinutes))
			: age.TotalDays < 1 ? Strings.Status.HoursAgo(Count(age.TotalHours))
			: Strings.Status.DaysAgo(Count(age.TotalDays)));
	}

	private static LocalizedText Count(double value) =>
		LocalizedText.FromLiteral(((int)value).ToString(CultureInfo.InvariantCulture));

	private UiValue<UiResource> Show(string slot, string name)
	{
		if (art(name) is { } handle)
		{
			_lastShown[slot] = handle;
			return UiValue.Of(handle);
		}

		return _lastShown.TryGetValue(slot, out var previous) ? UiValue.Of(previous) : UiValue.None<UiResource>();
	}

	private static string Degrees(double value) =>
		string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(value, MidpointRounding.AwayFromZero)}°");

	internal static LocalizedString ConditionText(WeatherCondition condition) => condition switch
	{
		WeatherCondition.Clear => Strings.Conditions.Clear(),
		WeatherCondition.MainlyClear => Strings.Conditions.MainlyClear(),
		WeatherCondition.PartlyCloudy => Strings.Conditions.PartlyCloudy(),
		WeatherCondition.Overcast => Strings.Conditions.Overcast(),
		WeatherCondition.Fog => Strings.Conditions.Fog(),
		WeatherCondition.Drizzle => Strings.Conditions.Drizzle(),
		WeatherCondition.FreezingDrizzle => Strings.Conditions.FreezingDrizzle(),
		WeatherCondition.Rain => Strings.Conditions.Rain(),
		WeatherCondition.HeavyRain => Strings.Conditions.HeavyRain(),
		WeatherCondition.FreezingRain => Strings.Conditions.FreezingRain(),
		WeatherCondition.Snow => Strings.Conditions.Snow(),
		WeatherCondition.HeavySnow => Strings.Conditions.HeavySnow(),
		WeatherCondition.SnowGrains => Strings.Conditions.SnowGrains(),
		WeatherCondition.Showers => Strings.Conditions.Showers(),
		WeatherCondition.HeavyShowers => Strings.Conditions.HeavyShowers(),
		WeatherCondition.SnowShowers => Strings.Conditions.SnowShowers(),
		WeatherCondition.Thunderstorm => Strings.Conditions.Thunderstorm(),
		WeatherCondition.ThunderstormHail => Strings.Conditions.ThunderstormHail(),
		_ => Strings.Conditions.Unknown(),
	};
}

/// <summary>Fixed data for the widget picker's sample and the developer previews.</summary>
internal static class SampleWeather
{
	internal static WeatherReport Report(DateTimeOffset now)
	{
		var today = DateOnly.FromDateTime(now.UtcDateTime);
		int[] codes = [2, 61, 95, 0, 3, 71, 45, 1];
		int[] highs = [72, 64, 70, 75, 66, 38, 55, 69];
		return new WeatherReport(
			new CurrentWeather(68, 2, IsDay: true),
			codes.Select((code, i) => new DailyForecast(today.AddDays(i), code, highs[i], highs[i] - 14)).ToList(),
			now);
	}
}
