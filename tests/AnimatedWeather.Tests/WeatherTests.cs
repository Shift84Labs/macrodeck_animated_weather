using System.Net;
using System.Text.Json;
using AnimatedWeather.Art;
using AnimatedWeather.Weather;
using AnimatedWeather.Widget;
using MacroDeck.Plugin.Testing;
using MacroDeck.Plugin.Testing.Fakes;
using MacroDeck.Ui.Model.Surfaces;
using MacroDeck.Ui.Runtime;
using NUnit.Framework;
using Serilog;

namespace AnimatedWeather.Tests;

[TestFixture]
public sealed class WmoCodeTests
{
	private static readonly int[] _documentedCodes = [0, 1, 2, 3, 45, 48, 51, 53, 55, 56, 57, 61, 63, 65, 66, 67, 71, 73, 75, 77, 80, 81, 82, 85, 86, 95, 96, 99];

	[Test]
	public void Every_documented_code_maps_to_a_known_condition()
	{
		foreach (var code in _documentedCodes)
		{
			Assert.That(WmoCodes.Map(code).Condition, Is.Not.EqualTo(WeatherCondition.Unknown), $"code {code}");
		}
	}

	[Test]
	public void An_undocumented_code_falls_back_to_the_plain_sky()
	{
		Assert.That(WmoCodes.Map(42), Is.SameAs(WmoCodes.Unknown));
		Assert.That(WmoCodes.Unknown.SceneFor(isDay: false), Is.EqualTo("plain_night"));
	}

	[Test]
	public void Every_picture_a_tile_can_ask_for_is_embedded()
	{
		var settings = WidgetSettings.Default with { ForecastDays = WidgetSettings.MaxForecastDays };
		foreach (var code in _documentedCodes.Append(42))
		{
			foreach (var isDay in new[] { true, false })
			{
				foreach (var animate in new[] { true, false })
				{
					var report = Report(code, isDay);
					foreach (var name in ArtNames.For(report, settings with { Animate = animate }))
					{
						Assert.That(EmbeddedArt.Exists(name), Is.True, name);
					}
				}
			}
		}

		Assert.That(EmbeddedArt.Exists(ArtNames.Scene(null, ArtNames.Wide, animate: true)), Is.True);
	}

	private static WeatherReport Report(int code, bool isDay) => new(
		new CurrentWeather(50, code, isDay),
		Enumerable.Range(0, 8).Select(day => new DailyForecast(new DateOnly(2026, 12, 4).AddDays(day), code, 60, 40)).ToList(),
		DateTimeOffset.UnixEpoch);
}

[TestFixture]
public sealed class WeatherViewTests
{
	[Test]
	public void Every_preview_builds_a_valid_tree()
	{
		var surface = new UiSurface { Kind = UiSurfaceKinds.Widget, SessionMode = UiSessionModes.Shared };
		foreach (var preview in new[] { WeatherPreviews.FiveDays(), WeatherPreviews.NoForecast(), WeatherPreviews.StormNight(), WeatherPreviews.NoLocation() })
		{
			using var view = new UiView(surface, preview);

			Assert.That(view.Tree, Is.Not.Null);
		}
	}
}

[TestFixture]
public sealed class OpenMeteoParsingTests
{
	internal const string Forecast = """
		{
		  "latitude": 52.52, "longitude": 13.41,
		  "current": { "time": "2026-12-04T10:00", "interval": 900, "temperature_2m": 4.6, "weather_code": 61, "is_day": 1 },
		  "daily": {
		    "time": ["2026-12-04", "2026-12-05", "2026-12-06"],
		    "weather_code": [61, 3, null],
		    "temperature_2m_max": [6.1, 5.0, 4.2],
		    "temperature_2m_min": [1.9, 0.4, -1.0]
		  }
		}
		""";

	[Test]
	public void A_forecast_parses_current_conditions_and_days()
	{
		var report = OpenMeteoClient.ParseForecast(Forecast, DateTimeOffset.UnixEpoch);

		Assert.That(report.Current, Is.EqualTo(new CurrentWeather(4.6, 61, true)));
		Assert.That(report.Days[1], Is.EqualTo(new DailyForecast(new DateOnly(2026, 12, 5), 3, 5.0, 0.4)));
	}

	[Test]
	public void A_day_with_missing_model_data_is_left_out()
	{
		var report = OpenMeteoClient.ParseForecast(Forecast, DateTimeOffset.UnixEpoch);

		Assert.That(report.Days, Has.Count.EqualTo(2));
	}

	[Test]
	public void A_search_result_names_the_place_region_and_country()
	{
		const string json = """{"results":[{"name":"Berlin","latitude":52.52437,"longitude":13.41053,"admin1":"Land Berlin","country":"Germany"}]}""";

		var place = OpenMeteoClient.ParseSearch(json).Single();

		Assert.That(place.Name, Is.EqualTo("Berlin, Land Berlin, Germany"));
		Assert.That(place.Latitude, Is.EqualTo(52.52437));
	}

	[Test]
	public void A_search_without_results_is_empty()
	{
		Assert.That(OpenMeteoClient.ParseSearch("""{"generationtime_ms":0.5}"""), Is.Empty);
	}

	[Test]
	public void The_forecast_request_asks_for_eight_days_in_the_chosen_unit()
	{
		var url = OpenMeteoClient.ForecastUrl(new WeatherLocation(52.52, 13.41, "Berlin"), TemperatureUnit.Celsius).ToString();

		Assert.That(url, Does.StartWith("https://api.open-meteo.com/v1/forecast?latitude=52.52&longitude=13.41"));
		Assert.That(url, Does.Contain("forecast_days=8").And.Contain("temperature_unit=celsius").And.Contain("timezone=auto"));
	}

	[Test]
	public void The_search_request_escapes_the_query_and_cleans_the_language()
	{
		var url = OpenMeteoClient.SearchUrl(" São Paulo ", "pt-BR").AbsoluteUri;

		Assert.That(url, Does.Contain("name=S%C3%A3o%20Paulo").And.Contain("language=pt"));
		Assert.That(OpenMeteoClient.SearchUrl("x", "1!").AbsoluteUri, Does.Contain("language=en"));
	}
}

[TestFixture]
public sealed class LocationAndSettingsTests
{
	[Test]
	public void A_location_survives_encoding()
	{
		var place = new WeatherLocation(52.52437, 13.41053, "Berlin, Germany");

		Assert.That(WeatherLocation.Decode(place.Encode()), Is.EqualTo(new WeatherLocation(52.5244, 13.4105, "Berlin, Germany")));
	}

	[TestCase("52.52, 13.41", true)]
	[TestCase("52.52 13.41", true)]
	[TestCase("91, 0", false)]
	[TestCase("Berlin", false)]
	public void Typed_coordinates_are_recognized(string text, bool valid)
	{
		Assert.That(WeatherLocation.TryParseCoordinates(text, out _, out _), Is.EqualTo(valid));
	}

	[Test]
	public void Garbage_location_text_reads_as_no_location()
	{
		Assert.That(WeatherLocation.Decode("somewhere|Name"), Is.Null);
		Assert.That(WeatherLocation.Decode(""), Is.Null);
	}

	[Test]
	public void Settings_read_leniently_with_defaults()
	{
		using var document = JsonDocument.Parse("""{"units":"celsius","forecast_days":12.4,"animate":false,"location":"1,2|Here"}""");

		var settings = WidgetSettings.Read(document.RootElement);

		Assert.That(settings, Is.EqualTo(new WidgetSettings(new WeatherLocation(1, 2, "Here"), TemperatureUnit.Celsius, 7, false)));
		Assert.That(WidgetSettings.Read(default), Is.EqualTo(WidgetSettings.Default));
	}

	[Test]
	public void The_default_data_matches_the_default_settings()
	{
		using var document = JsonDocument.Parse(WidgetSettings.DefaultData);

		Assert.That(WidgetSettings.Read(document.RootElement), Is.EqualTo(WidgetSettings.Default));
	}
}

[TestFixture]
public sealed class WeatherServiceTests
{
	private static readonly WeatherLocation _berlin = new(52.52, 13.41, "Berlin");

	[Test]
	public async Task Widgets_at_the_same_place_share_one_fetch()
	{
		var http = new StubHandler(_ => Ok());
		await using var service = Create(http, new ManualTimeProvider(DateTimeOffset.UnixEpoch), out _);

		using var first = service.Subscribe(_berlin, TemperatureUnit.Fahrenheit);
		using var second = service.Subscribe(_berlin with { Name = "Berlin again" }, TemperatureUnit.Fahrenheit);
		await WaitFor(() => first.Feed.Report.Peek() is not null);

		Assert.That(second.Feed, Is.SameAs(first.Feed));
		Assert.That(http.Calls, Is.EqualTo(1));
	}

	[Test]
	public async Task A_failed_fetch_marks_the_feed_and_backs_off()
	{
		var http = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
		var clock = new ManualTimeProvider(DateTimeOffset.UnixEpoch);
		await using var service = Create(http, clock, out _);

		using var subscription = service.Subscribe(_berlin, TemperatureUnit.Fahrenheit);
		await WaitFor(() => subscription.Feed.Failing.Peek());
		await service.RefreshAsync(subscription.Feed, CancellationToken.None);

		Assert.That(subscription.Feed.Report.Peek(), Is.Null);
		Assert.That(subscription.Feed.NextAttempt, Is.GreaterThan(clock.GetUtcNow()));
	}

	[Test]
	public async Task The_last_good_report_is_cached_and_restored()
	{
		var storage = new FakeIntegrationStorage();
		var clock = new ManualTimeProvider(DateTimeOffset.UnixEpoch);
		await using (var service = Create(new StubHandler(_ => Ok()), clock, out _))
		{
			await service.StartAsync(storage, CancellationToken.None);
			using var subscription = service.Subscribe(_berlin, TemperatureUnit.Celsius);
			await WaitFor(() => storage.Keys.Count > 0);
		}

		var offline = new StubHandler(_ => throw new HttpRequestException("offline"));
		await using var restarted = Create(offline, clock, out _);
		await restarted.StartAsync(storage, CancellationToken.None);
		using var restored = restarted.Subscribe(_berlin, TemperatureUnit.Celsius);

		Assert.That(restored.Feed.Report.Peek()?.Current.Code, Is.EqualTo(61));
		Assert.That(offline.Calls, Is.Zero, "a fresh cached report is not fetched again");
	}

	private static HttpResponseMessage Ok() => new(HttpStatusCode.OK) { Content = new StringContent(OpenMeteoParsingTests.Forecast) };

	private static WeatherService Create(StubHandler http, TimeProvider clock, out OpenMeteoClient client)
	{
		client = new OpenMeteoClient(new StubFactory(http));
		return new WeatherService(client, clock, new LoggerConfiguration().CreateLogger());
	}

	private static async Task WaitFor(Func<bool> condition)
	{
		for (var i = 0; i < 200 && !condition(); i++)
		{
			await Task.Delay(10);
		}

		Assert.That(condition(), Is.True, "timed out");
	}

	private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
	{
		private int _calls;

		internal int Calls => _calls;

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Interlocked.Increment(ref _calls);
			return Task.FromResult(respond(request));
		}
	}

	private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
	{
		public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
	}
}
