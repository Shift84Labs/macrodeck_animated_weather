using System.Globalization;
using AnimatedWeather.Art;
using AnimatedWeather.Weather;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Previews;
using MacroDeck.Ui.Widgets;

namespace AnimatedWeather.Widget;

/// <summary>
/// One tile's live resources: its weather subscription and a lease on the art it may draw. The lease moves
/// to the new art before a new report is shown, and both are released when Macro Deck ends the session.
/// </summary>
internal sealed class WidgetSession : IAsyncDisposable
{
	private readonly ArtLibrary _art;
	private readonly WidgetSettings _settings;
	private readonly WeatherSubscription? _subscription;
	private readonly Lock _gate = new();
	private IDisposable? _lease;
	private bool _disposed;

	private WidgetSession(ArtLibrary art, WidgetSettings settings, WeatherSubscription? subscription, WeatherReport? initial)
	{
		_art = art;
		_settings = settings;
		_subscription = subscription;
		Lease(initial);
		if (subscription is not null)
		{
			subscription.Feed.Updating += Lease;
		}
	}

	internal WeatherViewModel Model { get; private init; } = null!;

	internal static WidgetSession ForWidget(WidgetSettings settings, WeatherService weather, ArtLibrary art, CultureInfo culture)
	{
		var subscription = settings.Location is null ? null : weather.Subscribe(settings.Location, settings.Unit);
		var feed = subscription?.Feed;
		return new WidgetSession(art, settings, subscription, feed?.Report.Peek())
		{
			Model = new WeatherViewModel(
				() => feed?.Report.Value,
				() => feed?.Failing.Value ?? false,
				() => weather.Clock.Value,
				settings,
				culture,
				name => art.Handle(name).Value),
		};
	}

	/// <summary>The widget picker's sample: fixed data, nothing fetched.</summary>
	internal static WidgetSession ForSample(ArtLibrary art, CultureInfo culture)
	{
		var report = SampleWeather.Report(DateTimeOffset.UtcNow);
		var settings = WidgetSettings.Default with { Location = new WeatherLocation(0, 0, "Sample") };
		return new WidgetSession(art, settings, null, report)
		{
			Model = new WeatherViewModel(() => report, () => false, () => report.FetchedAt, settings, culture, name => art.Handle(name).Value),
		};
	}

	private void Lease(WeatherReport? report)
	{
		IDisposable? previous;
		lock (_gate)
		{
			if (_disposed)
			{
				return;
			}

			previous = _lease;
			_lease = _art.Acquire(ArtNames.For(report, _settings));
		}

		previous?.Dispose();
	}

	public ValueTask DisposeAsync()
	{
		lock (_gate)
		{
			_disposed = true;
		}

		if (_subscription is not null)
		{
			_subscription.Feed.Updating -= Lease;
			_subscription.Dispose();
		}

		_lease?.Dispose();
		return ValueTask.CompletedTask;
	}
}

/// <summary>Layouts for `macrodeck-plugin preview`. Art is not registered there, so tiles show the fallback color.</summary>
internal static class WeatherPreviews
{
	private static UiElement Sample(Func<WidgetSettings, WidgetSettings> adjust)
	{
		var report = SampleWeather.Report(DateTimeOffset.UtcNow);
		var settings = adjust(WidgetSettings.Default with { Location = new WeatherLocation(0, 0, "Sample") });
		var model = new WeatherViewModel(() => report, () => false, () => report.FetchedAt, settings, CultureInfo.GetCultureInfo("en-US"), _ => null);
		return WeatherView.Build(model, UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));
	}

	[UiPreview("Five days", Profile = UiPreviewProfiles.Widget)]
	public static UiElement FiveDays() => Sample(settings => settings);

	[UiPreview("No forecast", Profile = UiPreviewProfiles.Widget)]
	public static UiElement NoForecast() => Sample(settings => settings with { ForecastDays = 0 });

	[UiPreview("No location", Profile = UiPreviewProfiles.Widget)]
	public static UiElement NoLocation() =>
		WeatherView.Build(
			new WeatherViewModel(() => null, () => false, () => DateTimeOffset.UtcNow, WidgetSettings.Default, CultureInfo.GetCultureInfo("en-US"), _ => null),
			UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));
}
