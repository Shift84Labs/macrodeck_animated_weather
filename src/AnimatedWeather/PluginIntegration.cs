using AnimatedWeather.Spike;
using MacroDeck.Sdk;
using MacroDeck.Sdk.Actions;
using MacroDeck.Sdk.Ui;
using MacroDeck.Sdk.Widgets;
using MacroDeck.Ui.Model.Surfaces;
using MacroDeck.Ui.Runtime;
using MacroDeck.Ui.Widgets;
using Serilog;

namespace AnimatedWeather;

/// <summary>
/// The plugin's one integration. Stage 2 spike: one widget type whose backdrop is an animated picture.
/// </summary>
public sealed class PluginIntegration : IPluginIntegration, IWidgetTypeProvider, IUiProvider
{
	private const string SkySpikeLocalId = "sky-spike";

	private readonly ILogger _logger;
	private string? _skySpikeTypeId;

	public PluginIntegration(ILogger logger)
	{
		_logger = logger.ForContext<PluginIntegration>();
		Actions = [new LogMessageAction(logger)];
	}

	public IReadOnlyList<IActionDefinition> Actions { get; }

	public string ProviderName => "Animated Weather";

	public IReadOnlyList<UiSurfaceDeclaration> Surfaces { get; } =
	[
		new UiSurfaceDeclaration { Kind = UiSurfaceKinds.Widget, SessionMode = UiSessionModes.Shared },
		new UiSurfaceDeclaration { Kind = UiSurfaceKinds.Preview, SessionMode = UiSessionModes.Shared },
	];

	/// <summary>
	/// Runs once the session is established, and again after a non-resume reconnect or a configuration
	/// change, so it has to be safe to run repeatedly. Registering the same bytes again costs no upload.
	/// </summary>
	public async Task InitializeAsync(IIntegrationContext context)
	{
		await SpikeBackdrops.RegisterAsync(context.UiResources, CancellationToken.None);
		_logger.Information("Initialized; spike backdrops registered.");
	}

	public async Task InitializeAsync(IWidgetTypeProviderContext context, CancellationToken cancellationToken = default)
	{
		var registration = await context.RegisterWidgetTypeAsync(
			new WidgetTypeDescriptor(
				SkySpikeLocalId,
				Strings.Widgets.SkySpike.Name(),
				Strings.Widgets.SkySpike.Description(),
				DefaultData: SkySpikeSettings.DefaultData,
				DataSchema: SkySpikeSettings.DataSchema),
			cancellationToken);
		_skySpikeTypeId = registration.WidgetTypeId;
		_logger.Information("Registered widget type {WidgetTypeId}", _skySpikeTypeId);
	}

	public Task<IUiSession?> CreateSessionAsync(UiSessionRequest request, CancellationToken cancellationToken)
	{
		var surface = request.Surface;
		if (_skySpikeTypeId is null || !UiWidgetSurface.IsFor(surface, _skySpikeTypeId))
		{
			return Task.FromResult<IUiSession?>(null);
		}

		var settings = SkySpikeSettings.Read(UiWidgetSurface.Data(surface));
		var root = SkySpikeView.Build(settings, UiWidgetSafeArea.For(surface));
		return Task.FromResult<IUiSession?>(new ViewSession(new UiView(surface, root)));
	}

	public Task ShutdownAsync() => Task.CompletedTask;
}
