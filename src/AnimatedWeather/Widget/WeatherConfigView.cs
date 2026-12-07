using System.Globalization;
using AnimatedWeather.Weather;
using MacroDeck.Localization;
using MacroDeck.Ui.Config;
using MacroDeck.Ui.Config.Options;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Runtime;
using Serilog;

namespace AnimatedWeather.Widget;

/// <summary>
/// The widget's settings. Each saved input's key is the widget data key it writes; Macro Deck saves the values
/// and then opens a new tile session from them. The place search is a transient text field plus a Search
/// button that fill the Location choice, because a plugin-fed search inside one choice is not a documented
/// pattern. The saved place always stays in the choice, so its name shows before any search.
/// </summary>
internal sealed class WeatherConfigView
{
	private const int MinimumSearchLength = 2;
	private static readonly TimeSpan _typingPause = TimeSpan.FromMilliseconds(600);

	private readonly WidgetSettings _current;
	private readonly OpenMeteoClient _client;
	private readonly CultureInfo _culture;
	private readonly ILogger _logger;
	private readonly UiState<string> _query = new("");

	/// <summary>
	/// The saved settings. Each input is bound because Macro Deck saves the values the plugin's view holds: an
	/// unbound input never reports its value, so a change to it is dropped and a required one stays invalid.
	/// </summary>
	private readonly UiState<string> _location;
	private readonly UiState<string> _units;
	private readonly UiState<double> _forecastDays;
	private readonly UiState<bool> _animate;
	private readonly UiState<IReadOnlyList<WeatherLocation>> _results = new([]);
	private readonly UiState<bool> _searching = new(false);
	private readonly UiState<string?> _message = new(null);
	private CancellationTokenSource? _pending;

	private WeatherConfigView(WidgetSettings current, OpenMeteoClient client, CultureInfo culture, ILogger logger)
	{
		_logger = logger.ForContext<WeatherConfigView>();
		_current = current;
		_location = new UiState<string>(current.Location?.Encode() ?? "");
		_units = new UiState<string>(current.Unit == TemperatureUnit.Celsius ? WidgetSettings.Celsius : WidgetSettings.Fahrenheit);
		_forecastDays = new UiState<double>(current.ForecastDays);
		_animate = new UiState<bool>(current.Animate);
		_client = client;
		_culture = culture;
	}

	internal static UiElement Build(WidgetSettings current, OpenMeteoClient client, CultureInfo culture, ILogger logger) =>
		new WeatherConfigView(current, client, culture, logger).Root();

	private UiWidgetConfiguration Root() => new()
	{
		Key = "root",
		Properties = new UiWidgetProperties
		{
			Key = "properties",
			Children =
			[
				new UiStringInput
				{
					Key = "place_search",
					Label = UiText.Of(Strings.Settings.Search.Label()),
					Placeholder = UiText.Of(Strings.Settings.Search.Placeholder()),
					Transient = true,
					Binding = Bind.To(_query),
					Events = [UiEventHandler.OnAsync(UiConfigEvents.Change, OnQueryChangedAsync)],
				},
				new UiConfigButton
				{
					Key = "search",
					Label = UiText.Of(Strings.Settings.Search.Button()),
					Disabled = UiValue.From(() => _searching.Value),
					Events = [UiEventHandler.OnAsync(UiConfigEvents.Activate, cancellationToken => SearchNowAsync(cancellationToken))],
				},
				new UiChoiceInput
				{
					Key = WidgetSettings.LocationKey,
					Label = UiText.Of(Strings.Settings.Location.Label()),
					Description = UiText.Of(Strings.Settings.Location.Description()),
					Required = true,
					Cards = true,
					Binding = Bind.To(_location),
					Options = UiValue.From(LocationOptions),
					Loading = UiValue.From(() => _searching.Value),
					Error = UiValue.Optional(() => _message.Value is { } message ? UiValue.Of(message) : UiValue.None<string>()),
				},
				new UiChoiceInput
				{
					Key = WidgetSettings.UnitsKey,
					Label = UiText.Of(Strings.Settings.Units.Label()),
					Segmented = true,
					Binding = Bind.To(_units),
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
					Binding = Bind.To(_forecastDays),
					DefaultValue = UiValue.Of<double>(WidgetSettings.DefaultForecastDays),
				},
				new UiBooleanInput
				{
					Key = WidgetSettings.AnimateKey,
					Label = UiText.Of(Strings.Settings.Animate.Label()),
					Description = UiText.Of(Strings.Settings.Animate.Description()),
					Binding = Bind.To(_animate),
					DefaultValue = UiValue.Of(true),
				},
			],
		},
	};

	private IReadOnlyList<UiOption> LocationOptions()
	{
		var places = _results.Value;
		var options = new List<UiOption>(places.Count + 1);
		if (_current.Location is { } saved && !places.Any(place => place.Encode() == saved.Encode()))
		{
			options.Add(Option(saved));
		}

		options.AddRange(places.Select(Option));
		return options;
	}

	/// <summary>Searches once typing pauses; a newer keystroke cancels the older wait.</summary>
	private async Task OnQueryChangedAsync(UiEventData data, CancellationToken cancellationToken)
	{
		var hasText = data.TryGetString(out var text);
		if (hasText)
		{
			_query.Value = text;
		}

		_logger.Debug("Place search change: query length {Length}", _query.Value.Length);

		var pending = new CancellationTokenSource();
		Interlocked.Exchange(ref _pending, pending)?.Cancel();
		try
		{
			await Task.Delay(_typingPause, pending.Token).ConfigureAwait(false);
			await SearchNowAsync(cancellationToken).ConfigureAwait(false);
		}
		catch (OperationCanceledException)
		{
		}
	}

	private async Task SearchNowAsync(CancellationToken cancellationToken)
	{
		var text = _query.Value.Trim();
		_logger.Debug("Place search requested for {Length} characters", text.Length);
		if (text.Length < MinimumSearchLength)
		{
			return;
		}

		_searching.Value = true;
		_message.Value = null;
		try
		{
			var places = await FindAsync(text, _client, _culture, cancellationToken).ConfigureAwait(false);
			_results.Value = places;
			_logger.Debug("Place search returned {Count} places", places.Count);
			_message.Value = places.Count == 0 ? Resolve(Strings.Settings.Search.NoMatches()) : null;
		}
		catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
		{
			// The exception text stays in the log; the user gets a message they can act on.
			_message.Value = Resolve(Strings.Settings.Search.Failed());
			_logger.Warning("Place search failed: {Error}", exception.Message);
		}
		finally
		{
			_searching.Value = false;
		}
	}

	/// <summary>Typed coordinates are taken as-is; anything else is a city search.</summary>
	internal static async Task<IReadOnlyList<WeatherLocation>> FindAsync(
		string text, OpenMeteoClient client, CultureInfo culture, CancellationToken cancellationToken)
	{
		if (WeatherLocation.TryParseCoordinates(text, out var latitude, out var longitude))
		{
			return [new WeatherLocation(latitude, longitude, WeatherLocation.FormatCoordinates(latitude, longitude))];
		}

		return await client.SearchAsync(text, culture.TwoLetterISOLanguageName, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>An input's error is plain text, so a catalog string is resolved here, falling back to English.</summary>
	private string Resolve(LocalizedString text)
	{
		var key = text.Key.Name;
		return Strings.LocalizationCatalog.TryGetTemplate(_culture.TwoLetterISOLanguageName, key, out var local) ? local
			: Strings.LocalizationCatalog.TryGetTemplate("en", key, out var english) ? english
			: key;
	}

	private static UiOption Option(WeatherLocation place) => new()
	{
		Value = place.Encode(),
		Label = LocalizedText.FromLiteral(place.Name),
		Description = LocalizedText.FromLiteral(WeatherLocation.FormatCoordinates(place.Latitude, place.Longitude)),
	};
}
