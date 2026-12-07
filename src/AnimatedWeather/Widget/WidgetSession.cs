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

/// <summary>
/// Scenarios for `macrodeck-plugin preview` and the developer preview list. They borrow the running plugin's
/// art library when there is one; the lease is never released, which is fine for a developer preview.
/// </summary>
internal static class WeatherPreviews
{
	private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("en-US");

	private static UiElement Build(WeatherReport? report, WidgetSettings settings, DateTimeOffset? now = null)
	{
		var art = ArtLibrary.Attached;
		art?.Acquire(ArtNames.For(report, settings));
		var model = new WeatherViewModel(() => report, () => false, () => now ?? report?.FetchedAt ?? DateTimeOffset.UtcNow, settings, _culture,
			name => art?.Handle(name).Value);
		return WeatherView.Build(model, UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));
	}

	private static WidgetSettings Located => WidgetSettings.Default with { Location = new WeatherLocation(0, 0, "Sample") };

	[UiPreview("Five days", Profile = UiPreviewProfiles.Widget)]
	public static UiElement FiveDays() => Build(SampleWeather.Report(DateTimeOffset.UtcNow), Located);

	[UiPreview("No forecast", Profile = UiPreviewProfiles.Widget)]
	public static UiElement NoForecast() => Build(SampleWeather.Report(DateTimeOffset.UtcNow), Located with { ForecastDays = 0 });

	[UiPreview("Thunderstorm night", Profile = UiPreviewProfiles.Widget)]
	public static UiElement StormNight()
	{
		var sample = SampleWeather.Report(DateTimeOffset.UtcNow);
		return Build(sample with { Current = new CurrentWeather(61, 95, IsDay: false) }, Located);
	}

	/// <summary>
	/// The most text the tile can hold: a three-character temperature, the longest condition name, and data
	/// old enough to show the age line.
	/// </summary>
	[UiPreview("Longest text", Profile = UiPreviewProfiles.Widget)]
	public static UiElement LongestText()
	{
		var now = DateTimeOffset.UtcNow;
		var sample = SampleWeather.Report(now.AddHours(-2));
		return Build(sample with { Current = new CurrentWeather(-40, 99, IsDay: true) }, Located, now);
	}

	/// <summary>Data from two hours ago, so the age line shows.</summary>
	[UiPreview("Two hours old", Profile = UiPreviewProfiles.Widget)]
	public static UiElement TwoHoursOld()
	{
		var now = DateTimeOffset.UtcNow;
		return Build(SampleWeather.Report(now.AddHours(-2)), Located, now);
	}

	[UiPreview("No location", Profile = UiPreviewProfiles.Widget)]
	public static UiElement NoLocation() => Build(null, WidgetSettings.Default);
}
