using System.Globalization;
using AnimatedWeather.Weather;
using MacroDeck.Localization;
using MacroDeck.Ui.Config;
using MacroDeck.Ui.Config.Options;
using MacroDeck.Ui.Dsl;

namespace AnimatedWeather.Widget;

/// <summary>
/// The widget's settings. Each input's key is the widget data key it writes; Macro Deck saves the values and
/// then opens a new tile session from them.
/// </summary>
internal static class WeatherConfigView
{
	private const int MinimumSearchLength = 2;

	internal static UiElement Build(WidgetSettings current, OpenMeteoClient client, CultureInfo culture) => new UiWidgetConfiguration
	{
		Key = "root",
		Properties = new UiWidgetProperties
		{
			Key = "properties",
			Children =
			[
				new UiDynamicChoiceInput
				{
					Key = WidgetSettings.LocationKey,
					Label = UiText.Of(Strings.Settings.Location.Label()),
					Description = UiText.Of(Strings.Settings.Location.Description()),
					Placeholder = UiText.Of(Strings.Settings.Location.Placeholder()),
					Searchable = true,
					Required = true,
					OptionsState = new UiOptionsState(new UiOptionSource
					{
						Load = (query, cancellationToken) => SearchAsync(query.Filter, current.Location, client, culture, cancellationToken),
						FilterDebounceMilliseconds = 400,
					}),
				},
				new UiChoiceInput
				{
					Key = WidgetSettings.UnitsKey,
					Label = UiText.Of(Strings.Settings.Units.Label()),
					Segmented = true,
					DefaultValue = UiValue.Of(WidgetSettings.Fahrenheit),
					Options = UiValue.Of<IReadOnlyList<UiOption>>(
					[
						UiOption.Of(WidgetSettings.Fahrenheit, LocalizedText.FromLocalized(Strings.Settings.Units.Fahrenheit())),
						UiOption.Of(WidgetSettings.Celsius, LocalizedText.FromLocalized(Strings.Settings.Units.Celsius())),
					]),
				},
				new UiNumberInput
				{
					Key = WidgetSettings.ForecastDaysKey,
					Label = UiText.Of(Strings.Settings.ForecastDays.Label()),
					Description = UiText.Of(Strings.Settings.ForecastDays.Description()),
					Min = 0,
					Max = WidgetSettings.MaxForecastDays,
					Step = 1,
					ShowSlider = true,
					DefaultValue = UiValue.Of<double>(WidgetSettings.DefaultForecastDays),
				},
				new UiBooleanInput
				{
					Key = WidgetSettings.AnimateKey,
					Label = UiText.Of(Strings.Settings.Animate.Label()),
					Description = UiText.Of(Strings.Settings.Animate.Description()),
					DefaultValue = UiValue.Of(true),
				},
			],
		},
	};

	/// <summary>
	/// The saved place comes first so the field can show its name; typed coordinates are offered as-is;
	/// anything else of two or more letters is a city search.
	/// </summary>
	internal static async Task<UiOptionResult> SearchAsync(
		string? filter, WeatherLocation? saved, OpenMeteoClient client, CultureInfo culture, CancellationToken cancellationToken)
	{
		var text = filter?.Trim() ?? "";
		var options = new List<UiOption>();
		if (saved is not null && text.Length == 0)
		{
			options.Add(Option(saved));
		}

		if (WeatherLocation.TryParseCoordinates(text, out var latitude, out var longitude))
		{
			var typed = new WeatherLocation(latitude, longitude, WeatherLocation.FormatCoordinates(latitude, longitude));
			options.Add(Option(typed) with { Badge = LocalizedText.FromLocalized(Strings.Settings.Location.Coordinates()) });
		}
		else if (text.Length >= MinimumSearchLength)
		{
			try
			{
				var places = await client.SearchAsync(text, culture.TwoLetterISOLanguageName, cancellationToken).ConfigureAwait(false);
				options.AddRange(places.Select(Option));
			}
			catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
			{
				return UiOptionResult.Failed(exception.Message);
			}
		}

		return UiOptionResult.From(options);
	}

	private static UiOption Option(WeatherLocation place) => new()
	{
		Value = place.Encode(),
		Label = LocalizedText.FromLiteral(place.Name),
		Description = LocalizedText.FromLiteral(WeatherLocation.FormatCoordinates(place.Latitude, place.Longitude)),
	};
}
