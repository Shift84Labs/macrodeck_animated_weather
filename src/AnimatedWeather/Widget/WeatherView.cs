using MacroDeck.Ui.Components;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Model.Resources;

namespace AnimatedWeather.Widget;

/// <summary>
/// The weather tile. The client picks a layout from the tile's size and shape (in grid cells), so one tree
/// serves every size; node keys are unique across all variants, as the UI model requires. Text and icon sizes are fractions of the smaller side of the tile's content box.
/// </summary>
internal static class WeatherView
{
	private const string White = "#ffffff";
	private const string Strip = "#0000004d";
	private const string Clear = "#00000000";
	private const string Fallback = "#33404f";

	internal static UiElement Build(WeatherViewModel model, UiSize padding) => new UiResponsive
	{
		Key = "weather",
		Variants =
		[
			new UiResponsiveVariant { MaxWidth = 1.4, MaxHeight = 1.4, Content = Compact(model, padding) },
			new UiResponsiveVariant { MinAspect = 5.4, Content = Wide(model, padding, 5) },
			new UiResponsiveVariant { MinAspect = 3.6, Content = Wide(model, padding, 4) },
			new UiResponsiveVariant { MinAspect = 3.0, Content = Wide(model, padding, 3) },
			new UiResponsiveVariant { MinAspect = 2.5, Content = Wide(model, padding, 2) },
			new UiResponsiveVariant { MinAspect = 1.5, MaxHeight = 1.4, Content = Wide(model, padding, 0) },
			new UiResponsiveVariant { MaxAspect = 0.45, Content = Tall(model, padding, 5) },
			new UiResponsiveVariant { MaxAspect = 0.6, Content = Tall(model, padding, 3) },
			new UiResponsiveVariant { MaxAspect = 0.8, Content = Tall(model, padding, 2) },
			new UiResponsiveVariant { MinAspect = 1.3, Content = Stacked(model, padding, 7, wide: true) },
		],
		Default = Stacked(model, padding, 4, wide: false),
	};

	/// <summary>
	/// 1x1: temperature and icon, condition underneath. Macro Deck shrinks text to fit but can stop a pixel
	/// short and clip it, so the sizes leave a few pixels spare for "-40°" beside the icon. A long condition
	/// wraps to a second line.
	/// </summary>
	private static UiButton Compact(WeatherViewModel model, UiSize padding) =>
		Sky(model, padding, wide: false, "compact", UiComponentDirections.Vertical,
		[
			Row("top", UiComponentJustify.SpaceBetween,
			[
				Temperature(model, 0.26),
				Icon(model, 0.30),
			]),
			Headline(model, 0.13, maxLines: 2),
		]);

	/// <summary>A short, wide tile: current conditions on the left, forecast days to the right.</summary>
	private static UiButton Wide(WeatherViewModel model, UiSize padding, int maxDays)
	{
		var days = Math.Min(maxDays, model.Settings.ForecastDays);
		UiElement[] children = days > 0
			? [Current(model, 0.36, 0.12, 0.1, headlineLines: 1), Icon(model, 0.56), Forecast(model, days, horizontal: true, 0.15, 0.32, 0.14)]
			: [Current(model, 0.36, 0.12, 0.1, headlineLines: 1), Icon(model, 0.56)];
		return Sky(model, padding, wide: true, $"wide-{maxDays}", UiComponentDirections.Horizontal, children);
	}

	/// <summary>A square or landscape tile at least two cells high: current conditions above a forecast row.</summary>
	private static UiButton Stacked(WeatherViewModel model, UiSize padding, int maxDays, bool wide)
	{
		var days = Math.Min(maxDays, model.Settings.ForecastDays);
		var top = Row("top", UiComponentJustify.SpaceBetween,
		[
			Current(model, 0.26, 0.085, 0.075, headlineLines: 2),
			Icon(model, 0.36),
		]);
		UiElement[] children = days > 0 ? [top, Forecast(model, days, horizontal: true, 0.065, 0.15, 0.06)] : [top];
		return Sky(model, padding, wide, $"stacked-{maxDays}", UiComponentDirections.Vertical, children);
	}

	/// <summary>A portrait tile: current conditions on top, forecast days as a list.</summary>
	private static UiButton Tall(WeatherViewModel model, UiSize padding, int maxDays)
	{
		var days = Math.Min(maxDays, model.Settings.ForecastDays);
		var top = new UiStack
		{
			Key = "top",
			Children =
			[
				Row("now", UiComponentJustify.SpaceBetween, [Temperature(model, 0.26), Icon(model, 0.30)]),
				Headline(model, 0.12, maxLines: 2),
				HighLow(model, 0.1),
			],
		};
		UiElement[] children = days > 0 ? [top, Forecast(model, days, horizontal: false, 0.1, 0.16, 0.1)] : [top];
		return Sky(model, padding, wide: false, $"tall-{maxDays}", UiComponentDirections.Vertical, children);
	}

	private static UiButton Sky(WeatherViewModel model, UiSize padding, bool wide, string key, string direction, IReadOnlyList<UiElement> children) => new()
	{
		Key = key,
		Background = Fallback,
		Source = UiValue.Optional(() => model.Scene(wide)),
		Fit = UiComponentImageFits.Cover,
		Transition = UiComponentImageTransitions.Crossfade,
		Padding = padding,
		Direction = direction,
		Justify = UiComponentJustify.SpaceBetween,
		Align = direction == UiComponentDirections.Horizontal ? UiComponentAlignments.Center : UiComponentAlignments.Stretch,
		Children = children,
	};

	private static UiStack Row(string key, string justify, IReadOnlyList<UiElement> children) => new()
	{
		Key = key,
		Direction = UiComponentDirections.Horizontal,
		Justify = justify,
		Align = UiComponentAlignments.Start,
		Children = children,
	};

	/// <summary>
	/// Temperature, condition, today's high and low, and the age line once data is stale. A one-row-high tile
	/// has no height for a wrapped condition, so it keeps the condition to one line.
	/// </summary>
	private static UiStack Current(WeatherViewModel model, double temperature, double headline, double detail, int headlineLines) => new()
	{
		Key = "current",
		Children =
		[
			Temperature(model, temperature),
			Headline(model, headline, headlineLines),
			HighLow(model, detail),
			Age(model, detail * 0.85),
		],
	};

	private static UiTextRun Temperature(WeatherViewModel model, double size) => new()
	{
		Key = "temperature",
		Text = UiText.From(model.Temperature),
		Size = size,
		MinSize = size * 0.6,
		Weight = UiComponentTextWeights.SemiBold,
		Color = White,
		Shadow = true,
		MaxLines = 1,
	};

	private static UiTextRun Headline(WeatherViewModel model, double size, int maxLines = 1) =>
		Text("headline", UiText.FromLocalized(model.Headline), size, maxLines);

	private static UiTextRun HighLow(WeatherViewModel model, double size) => Text("high-low", UiText.From(model.HighLow), size);

	private static UiTextRun Age(WeatherViewModel model, double size) => Text("age", UiText.Optional(model.Age), size);

	private static UiTextRun Text(string key, UiText text, double size, int maxLines = 1) => new()
	{
		Key = key,
		Text = text,
		Size = size,
		MinSize = size * 0.7,
		Color = White,
		Shadow = true,
		MaxLines = maxLines,
	};

	/// <summary>The Meteocons "not available" icon is dark gray, so it is drawn white to show on night skies.</summary>
	private static UiImage Icon(WeatherViewModel model, double size) => new()
	{
		Key = "icon",
		Source = UiValue.Optional(model.CurrentIcon),
		Size = size,
		Tint = UiValue.Optional(() => model.IsUnknown ? UiValue.Of(White) : UiValue.None<string>()),
	};

	/// <summary>
	/// The forecast strip. A button rather than a stack because Macro Deck only rounds buttons; the tile corner
	/// gives it the same radius as the tile around it.
	/// </summary>
	private static UiButton Forecast(WeatherViewModel model, int days, bool horizontal, double label, double icon, double temperatures) => new()
	{
		Key = "forecast",
		Direction = horizontal ? UiComponentDirections.Horizontal : UiComponentDirections.Vertical,
		Justify = UiComponentJustify.SpaceBetween,
		Corner = UiComponentButtonCorners.Tile,
		Background = UiValue.From(() => model.Report is null ? Clear : Strip),
		Padding = 0.03,
		Gap = 0.05,
		Children = Enumerable.Range(1, days).Select(day => ForecastDay(model, day, horizontal, label, icon, temperatures)).ToArray(),
	};

	private static UiStack ForecastDay(WeatherViewModel model, int day, bool horizontal, double label, double icon, double temperatures) => new()
	{
		Key = $"day-{day}",
		Direction = horizontal ? UiComponentDirections.Vertical : UiComponentDirections.Horizontal,
		Justify = horizontal ? UiComponentJustify.Start : UiComponentJustify.SpaceBetween,
		Align = UiComponentAlignments.Center,
		Children =
		[
			Text("name", UiText.From(() => model.DayName(day)), label),
			new UiImage { Key = "icon", Source = UiValue.Optional(() => model.DayIcon(day)), Size = icon },
			Text("temperatures", UiText.From(() => model.DayHighLow(day)), temperatures),
		],
	};
}
