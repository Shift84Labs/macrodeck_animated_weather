using System.Text.Json;
using MacroDeck.Sdk.Logging;
using MacroDeck.Sdk.Storage;
using MacroDeck.Ui.Runtime;
using Serilog;

namespace AnimatedWeather.Weather;

/// <summary>
/// One feed per location and unit, shared by every widget showing it. A feed refreshes at most every
/// <see cref="RefreshInterval"/> (Open-Meteo updates current conditions every 15 minutes) and only while a
/// widget is subscribed. The last good report of every feed is kept in integration storage, so a restart or
/// an outage still shows the last data with its age.
/// </summary>
internal sealed class WeatherService : IAsyncDisposable
{
	internal static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);
	private static readonly TimeSpan _tick = TimeSpan.FromSeconds(30);
	private static readonly TimeSpan _maxRetryDelay = TimeSpan.FromMinutes(15);
	private static readonly TimeSpan _idleFeedLifetime = TimeSpan.FromHours(1);
	private const string CacheKey = "weather_cache.json";

	private readonly OpenMeteoClient _client;
	private readonly TimeProvider _time;
	private readonly ILogger _logger;
	private readonly Dictionary<string, WeatherFeed> _feeds = new(StringComparer.Ordinal);
	private readonly Lock _gate = new();
	private readonly CancellationTokenSource _stopping = new();
	private IIntegrationStorage? _storage;
	private Task? _loop;

	public WeatherService(OpenMeteoClient client, TimeProvider time, ILogger logger)
	{
		_client = client;
		_time = time;
		_logger = logger.ForContext<WeatherService>();
		Clock = new UiState<DateTimeOffset>(time.GetUtcNow());
	}

	/// <summary>Ticks every 30 seconds, so a view can show the age of its data.</summary>
	internal UiState<DateTimeOffset> Clock { get; }

	/// <summary>Safe to call on every InitializeAsync: the first call loads the cache and starts the loop.</summary>
	internal async Task StartAsync(IIntegrationStorage storage, CancellationToken cancellationToken)
	{
		_storage = storage;
		if (_loop is not null)
		{
			return;
		}

		await LoadCacheAsync(storage, cancellationToken).ConfigureAwait(false);
		_loop = Task.Run(() => RunAsync(_stopping.Token), CancellationToken.None);
	}

	/// <summary>Subscribes a widget to a feed; dispose the result when the widget's session ends.</summary>
	internal WeatherSubscription Subscribe(WeatherLocation location, TemperatureUnit unit)
	{
		WeatherFeed feed;
		lock (_gate)
		{
			var key = location.CacheKey(unit);
			if (!_feeds.TryGetValue(key, out feed!))
			{
				feed = new WeatherFeed(key, location, unit);
				_feeds[key] = feed;
			}

			feed.Subscribers++;
		}

		if (IsDue(feed, _time.GetUtcNow()))
		{
			_ = RefreshAsync(feed, _stopping.Token);
		}

		return new WeatherSubscription(feed, () => Unsubscribe(feed));
	}

	private void Unsubscribe(WeatherFeed feed)
	{
		lock (_gate)
		{
			feed.Subscribers--;
			feed.IdleSince = _time.GetUtcNow();
		}
	}

	private async Task RunAsync(CancellationToken cancellationToken)
	{
		using var timer = new PeriodicTimer(_tick, _time);
		try
		{
			while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
			{
				var now = _time.GetUtcNow();
				Clock.Value = now;
				foreach (var feed in DueFeeds(now))
				{
					await RefreshAsync(feed, cancellationToken).ConfigureAwait(false);
				}
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
	}

	private List<WeatherFeed> DueFeeds(DateTimeOffset now)
	{
		lock (_gate)
		{
			foreach (var idle in _feeds.Values.Where(feed => feed.Subscribers <= 0 && now - feed.IdleSince > _idleFeedLifetime).ToList())
			{
				_feeds.Remove(idle.Key);
			}

			return _feeds.Values.Where(feed => feed.Subscribers > 0 && IsDue(feed, now)).ToList();
		}
	}

	private static bool IsDue(WeatherFeed feed, DateTimeOffset now) =>
		!feed.Fetching
		&& now >= feed.NextAttempt
		&& (feed.Report.Peek() is not { } report || now - report.FetchedAt >= RefreshInterval);

	internal async Task RefreshAsync(WeatherFeed feed, CancellationToken cancellationToken)
	{
		lock (_gate)
		{
			if (feed.Fetching)
			{
				return;
			}

			feed.Fetching = true;
		}

		try
		{
			var report = await _client.GetForecastAsync(feed.Location, feed.Unit, cancellationToken).ConfigureAwait(false);
			feed.Publish(report);
			feed.Failing.Value = false;
			feed.ConsecutiveFailures = 0;
			if (feed.Failures.RecordSuccess() is { } recovered)
			{
				_logger.Information("Weather for {Feed} is back after {Failures} failed attempts over {Duration}", feed.Key, recovered.Failures, recovered.Duration);
			}

			await SaveCacheAsync(cancellationToken).ConfigureAwait(false);
		}
		catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException
			&& !cancellationToken.IsCancellationRequested)
		{
			feed.Failing.Value = true;
			feed.ConsecutiveFailures++;
			var delay = TimeSpan.FromMinutes(Math.Min(_maxRetryDelay.TotalMinutes, Math.Pow(2, feed.ConsecutiveFailures - 1)));
			feed.NextAttempt = _time.GetUtcNow() + delay;
			var signal = feed.Failures.RecordFailure(exception.Message);
			if (signal.Kind != FailureEpisodeSignalKind.Quiet)
			{
				_logger.Warning("Weather for {Feed} failed {Count} times in a row, retrying in {Delay}: {Error}", feed.Key, signal.ConsecutiveFailures, delay, signal.LastError);
			}
		}
		finally
		{
			lock (_gate)
			{
				feed.Fetching = false;
			}
		}
	}

	private async Task LoadCacheAsync(IIntegrationStorage storage, CancellationToken cancellationToken)
	{
		try
		{
			var result = await storage.ReadAsync(CacheKey, cancellationToken: cancellationToken).ConfigureAwait(false);
			if (result.Status != IntegrationStorageReadStatus.Found)
			{
				return;
			}

			var cached = JsonSerializer.Deserialize<List<CachedFeed>>(result.Content ?? "[]") ?? [];
			lock (_gate)
			{
				foreach (var entry in cached)
				{
					var feed = new WeatherFeed(entry.Location.CacheKey(entry.Unit), entry.Location, entry.Unit) { IdleSince = _time.GetUtcNow() };
					feed.Report.Value = entry.Report;
					_feeds[feed.Key] = feed;
				}
			}
		}
		catch (Exception exception) when (exception is JsonException or InvalidOperationException or NotSupportedException)
		{
			_logger.Warning("Ignoring the unreadable weather cache: {Error}", exception.Message);
		}
	}

	private async Task SaveCacheAsync(CancellationToken cancellationToken)
	{
		if (_storage is null)
		{
			return;
		}

		List<CachedFeed> snapshot;
		lock (_gate)
		{
			snapshot = _feeds.Values
				.Where(feed => feed.Report.Peek() is not null)
				.Select(feed => new CachedFeed(feed.Location, feed.Unit, feed.Report.Peek()!))
				.ToList();
		}

		try
		{
			await _storage.WriteAsync(CacheKey, JsonSerializer.Serialize(snapshot), cancellationToken).ConfigureAwait(false);
		}
		catch (InvalidOperationException exception)
		{
			_logger.Debug("Weather cache not saved: {Error}", exception.Message);
		}
	}

	public async ValueTask DisposeAsync()
	{
		await _stopping.CancelAsync().ConfigureAwait(false);
		if (_loop is not null)
		{
			await _loop.ConfigureAwait(false);
		}

		_stopping.Dispose();
	}

	private sealed record CachedFeed(WeatherLocation Location, TemperatureUnit Unit, WeatherReport Report);
}

internal sealed class WeatherFeed(string key, WeatherLocation location, TemperatureUnit unit)
{
	internal string Key { get; } = key;
	internal WeatherLocation Location { get; } = location;
	internal TemperatureUnit Unit { get; } = unit;
	internal UiState<WeatherReport?> Report { get; } = new(null);
	internal UiState<bool> Failing { get; } = new(false);
	internal FailureEpisodeTracker Failures { get; } = new();
	internal int Subscribers { get; set; }
	internal DateTimeOffset IdleSince { get; set; }
	internal DateTimeOffset NextAttempt { get; set; }
	internal int ConsecutiveFailures { get; set; }
	internal bool Fetching { get; set; }

	/// <summary>Raised before the report state changes, so a widget can lease the new art before it is drawn.</summary>
	internal event Action<WeatherReport>? Updating;

	internal void Publish(WeatherReport report)
	{
		Updating?.Invoke(report);
		Report.Value = report;
	}
}

internal sealed class WeatherSubscription(WeatherFeed feed, Action release) : IDisposable
{
	private Action? _release = release;

	internal WeatherFeed Feed { get; } = feed;

	public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
}
