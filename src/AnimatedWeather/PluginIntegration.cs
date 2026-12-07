using System.Globalization;
using System.Text.Json;
using AnimatedWeather.Art;
using AnimatedWeather.Weather;
using AnimatedWeather.Widget;
using MacroDeck.Sdk;
using MacroDeck.Sdk.Actions;
using MacroDeck.Sdk.Ui;
using MacroDeck.Sdk.Widgets;
using MacroDeck.Ui.Model.Surfaces;
using MacroDeck.Ui.Runtime;
using MacroDeck.Ui.Widgets;
using Serilog;

namespace AnimatedWeather;

/// <summary>The plugin's one integration: the Animated Weather widget type, its tiles and its settings.</summary>
internal sealed class PluginIntegration : IPluginIntegration, IWidgetTypeProvider, IUiProvider
{
	private const string WeatherLocalId = "weather";

	private readonly ILogger _logger;
	private readonly WeatherService _weather;
	private readonly ArtLibrary _art;
	private readonly OpenMeteoClient _client;
	private string? _weatherTypeId;

	public PluginIntegration(ILogger logger, WeatherService weather, ArtLibrary art, OpenMeteoClient client)
	{
		_logger = logger.ForContext<PluginIntegration>();
		_weather = weather;
		_art = art;
		_client = client;
	}

	public IReadOnlyList<IActionDefinition> Actions { get; } = [];

	public string ProviderName => "Animated Weather";

	public IReadOnlyList<UiSurfaceDeclaration> Surfaces { get; } =
	[
		new UiSurfaceDeclaration { Kind = UiSurfaceKinds.Widget, SessionMode = UiSessionModes.Shared },
		new UiSurfaceDeclaration { Kind = UiSurfaceKinds.Preview, SessionMode = UiSessionModes.Shared },
		new UiSurfaceDeclaration { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared },
	];

	/// <summary>
	/// Runs once the session is established, and again after a non-resume reconnect or a configuration
	/// change, so it has to be safe to run repeatedly.
	/// </summary>
	public async Task InitializeAsync(IIntegrationContext context)
	{
		_art.Attach(context.UiResources);
		await _weather.StartAsync(context.Storage, CancellationToken.None).ConfigureAwait(false);
		_logger.Information("Initialized");
	}

	public async Task InitializeAsync(IWidgetTypeProviderContext context, CancellationToken cancellationToken = default)
	{
		var registration = await context.RegisterWidgetTypeAsync(
			new WidgetTypeDescriptor(
				WeatherLocalId,
				Strings.Widgets.Weather.Name(),
				Strings.Widgets.Weather.Description(),
				DefaultData: WidgetSettings.DefaultData,
				DataSchema: WidgetSettings.DataSchema,
				HasConfiguration: true),
			cancellationToken).ConfigureAwait(false);
		_weatherTypeId = registration.WidgetTypeId;
		_logger.Information("Registered widget type {WidgetTypeId}", _weatherTypeId);
	}

	public Task<IUiSession?> CreateSessionAsync(UiSessionRequest request, CancellationToken cancellationToken)
	{
		var surface = request.Surface;
		_logger.Debug("View requested: {Kind}", surface.Kind);
		if (_weatherTypeId is null)
		{
			return Task.FromResult<IUiSession?>(null);
		}

		if (UiWidgetSurface.IsConfigurationFor(surface, _weatherTypeId))
		{
			var current = WidgetSettings.Read(ConfigData(surface));
			var config = WeatherConfigView.Build(current, _client, CultureOf(surface), _logger);
			return Task.FromResult<IUiSession?>(new ViewSession(new UiView(surface, config)));
		}

		if (UiWidgetSurface.IsSampleRequested(surface) && IsWeatherType(surface))
		{
			return Task.FromResult<IUiSession?>(TileSession(surface, WidgetSession.ForSample(_art, CultureOf(surface))));
		}

		// A deck tile, or the settings editor's live preview, which carries the draft settings as its data.
		if (IsWeatherType(surface))
		{
			var settings = WidgetSettings.Read(UiWidgetSurface.Data(surface));
			return Task.FromResult<IUiSession?>(TileSession(surface, WidgetSession.ForWidget(settings, _weather, _art, CultureOf(surface))));
		}

		return Task.FromResult<IUiSession?>(null);
	}

	private static ViewSession TileSession(UiSurface surface, WidgetSession tile) =>
		new(new UiView(surface, WeatherView.Build(tile.Model, UiWidgetSafeArea.For(surface))), tile);

	private bool IsWeatherType(UiSurface surface) =>
		UiWidgetSurface.IsFor(surface, _weatherTypeId!)
		|| (surface.Attributes is { } attributes
			&& attributes.TryGetValue(UiWidgetSurfaceAttributes.WidgetType, out var type)
			&& type.ValueKind == JsonValueKind.String
			&& type.GetString() == _weatherTypeId);

	private static JsonElement ConfigData(UiSurface surface) =>
		surface.Attributes is { } attributes && attributes.TryGetValue(UiConfigSurfaceAttributes.WidgetData, out var data) ? data : default;

	private static CultureInfo CultureOf(UiSurface surface)
	{
		try
		{
			return UiWidgetSurface.Culture(surface) is { Length: > 0 } name ? CultureInfo.GetCultureInfo(name) : CultureInfo.CurrentUICulture;
		}
		catch (CultureNotFoundException)
		{
			return CultureInfo.CurrentUICulture;
		}
	}

	public Task ShutdownAsync() => Task.CompletedTask;
}
