using System.Net;
using System.Text.Json;
using AnimatedWeather.Weather;
using AnimatedWeather.Widget;
using MacroDeck.Ui.Model.Events;
using MacroDeck.Ui.Model.Nodes;
using MacroDeck.Ui.Model.Surfaces;
using MacroDeck.Ui.Runtime;
using NUnit.Framework;
using Serilog;

namespace AnimatedWeather.Tests;

[TestFixture]
public sealed class ConfigViewTests
{
	private const string Results = """
		{"results":[
		  {"name":"Berlin","latitude":52.52,"longitude":13.41,"admin1":"Land Berlin","country":"Germany"},
		  {"name":"Berlin","latitude":44.47,"longitude":-71.19,"admin1":"New Hampshire","country":"United States"}]}
		""";

	[Test]
	public async Task Typing_a_place_fills_the_location_choice()
	{
		var client = new OpenMeteoClient(new StubFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Results) })));
		var root = WeatherConfigView.Build(WidgetSettings.Default, client, System.Globalization.CultureInfo.GetCultureInfo("en-US"), new LoggerConfiguration().CreateLogger());
		using var view = new UiView(new UiSurface { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared }, root);
		Dump(view.Tree.Root, "");
		var search = Find(view.Tree.Root, node => node.Id.EndsWith("place_search", StringComparison.Ordinal));
		TestContext.Out.WriteLine($"location before: {Describe(Find(view.Tree.Root, IsLocation))}");

		view.Dispatch(new UiEvent { NodeId = search.Id, Name = "change", Data = JsonDocument.Parse("\"Berlin\"").RootElement });
		await Task.Delay(1500);
		await view.WhenIdleAsync();

		foreach (var patch in view.DrainPatches())
		{
			TestContext.Out.WriteLine($"patch {patch.FromRevision}->{patch.ToRevision}: {JsonSerializer.Serialize(patch.Operations)}");
		}

		var location = Find(view.Tree.Root, IsLocation);
		TestContext.Out.WriteLine($"location after: {Describe(location)}");
		Assert.That(location.Properties["options"].GetRawText(), Does.Contain("Germany"));
	}

	[Test]
	public async Task A_host_that_drains_on_changed_receives_the_options()
	{
		var client = new OpenMeteoClient(new StubFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Results) })));
		var root = WeatherConfigView.Build(WidgetSettings.Default, client, System.Globalization.CultureInfo.GetCultureInfo("en-US"), new LoggerConfiguration().CreateLogger());
		await using var session = new ViewSession(new UiView(new UiSurface { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared }, root));
		var tree = session.BuildTree();
		var received = new List<string>();
		var changed = 0;
		session.Changed += (_, _) =>
		{
			Interlocked.Increment(ref changed);
			lock (received)
			{
				received.AddRange(session.DrainPatches().Select(patch => JsonSerializer.Serialize(patch.Operations)));
			}
		};

		var search = Find(tree.Root, node => node.Id.EndsWith("place_search", StringComparison.Ordinal));
		session.Dispatch(new UiEvent { NodeId = search.Id, Name = "change", Data = JsonDocument.Parse("\"Berlin\"").RootElement });
		await Task.Delay(2000);

		TestContext.Out.WriteLine($"changed raised {changed} times");
		lock (received)
		{
			foreach (var patch in received)
			{
				TestContext.Out.WriteLine(patch);
			}

			Assert.That(string.Join("\n", received), Does.Contain("Germany"));
		}
	}

	[Test]
	public async Task Picking_a_place_clears_the_required_error()
	{
		var client = new OpenMeteoClient(new StubFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Results) })));
		var root = WeatherConfigView.Build(WidgetSettings.Default, client, System.Globalization.CultureInfo.GetCultureInfo("en-US"), new LoggerConfiguration().CreateLogger());
		using var view = new UiView(new UiSurface { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared }, root);
		Dump(view.Tree.Root, "");
		var search = Find(view.Tree.Root, node => node.Id.EndsWith("place_search", StringComparison.Ordinal));
		view.Dispatch(new UiEvent { NodeId = search.Id, Name = "change", Data = JsonDocument.Parse("\"Berlin\"").RootElement });
		await Task.Delay(1500);
		await view.WhenIdleAsync();
		view.DrainPatches();

		view.Dispatch(new UiEvent { NodeId = "location", Name = "change", Data = JsonDocument.Parse("\"52.52,13.41|Berlin, Land Berlin, Germany\"").RootElement });
		await view.WhenIdleAsync();
		foreach (var patch in view.DrainPatches())
		{
			TestContext.Out.WriteLine($"patch {patch.FromRevision}->{patch.ToRevision}: {JsonSerializer.Serialize(patch.Operations)}");
		}

		var location = Find(view.Tree.Root, IsLocation);
		TestContext.Out.WriteLine($"location after pick: {Describe(location)}");
		Assert.That(location.Properties.ContainsKey("invalid") && location.Properties["invalid"].GetBoolean(), Is.False);
	}

	/// <summary>
	/// Macro Deck saves the values the plugin's view holds, and an unbound input never tells the view its value,
	/// so a change to it is silently dropped on save.
	/// </summary>
	[TestCase("units", "\"celsius\"", "\"celsius\"")]
	[TestCase("forecast_days", "3", "3")]
	[TestCase("animate", "false", "false")]
	public async Task A_changed_setting_reaches_the_view(string key, string sent, string expected)
	{
		var client = new OpenMeteoClient(new StubFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Results) })));
		var root = WeatherConfigView.Build(WidgetSettings.Default, client, System.Globalization.CultureInfo.GetCultureInfo("en-US"), new LoggerConfiguration().CreateLogger());
		using var view = new UiView(new UiSurface { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared }, root);
		var input = Find(view.Tree.Root, node => node.Id == key);
		Assert.That(input.Properties.ContainsKey("events"), Is.True, $"{key} is not bound");

		view.Dispatch(new UiEvent { NodeId = input.Id, Name = "change", Data = JsonDocument.Parse(sent).RootElement });
		await view.WhenIdleAsync();

		var after = Find(view.Tree.Root, node => node.Id == key);
		Assert.That(after.Properties["value"].GetRawText(), Is.EqualTo(expected));
	}

	[Test]
	public async Task A_failed_search_shows_a_message_not_the_exception()
	{
		var client = new OpenMeteoClient(new StubFactory(new StubHandler(_ => throw new HttpRequestException("Name or service not known (geocoding-api.open-meteo.com:443)"))));
		var root = WeatherConfigView.Build(WidgetSettings.Default, client, System.Globalization.CultureInfo.GetCultureInfo("en-US"), new LoggerConfiguration().CreateLogger());
		using var view = new UiView(new UiSurface { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared }, root);
		var search = Find(view.Tree.Root, node => node.Id.EndsWith("place_search", StringComparison.Ordinal));

		view.Dispatch(new UiEvent { NodeId = search.Id, Name = "change", Data = JsonDocument.Parse("\"Berlin\"").RootElement });
		await Task.Delay(1500);
		await view.WhenIdleAsync();

		var error = Find(view.Tree.Root, IsLocation).Properties["error"].GetRawText();
		Assert.That(error, Does.Contain("Could not reach Open-Meteo"));
		Assert.That(error, Does.Not.Contain("Name or service"));
	}

	[Test]
	public async Task A_search_with_no_matches_says_so_in_words()
	{
		var client = new OpenMeteoClient(new StubFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") })));
		var root = WeatherConfigView.Build(WidgetSettings.Default, client, System.Globalization.CultureInfo.GetCultureInfo("en-US"), new LoggerConfiguration().CreateLogger());
		using var view = new UiView(new UiSurface { Kind = UiSurfaceKinds.Config, SessionMode = UiSessionModes.Shared }, root);
		var search = Find(view.Tree.Root, node => node.Id.EndsWith("place_search", StringComparison.Ordinal));

		view.Dispatch(new UiEvent { NodeId = search.Id, Name = "change", Data = JsonDocument.Parse("\"Nowhereville\"").RootElement });
		await Task.Delay(1500);
		await view.WhenIdleAsync();

		Assert.That(Find(view.Tree.Root, IsLocation).Properties["error"].GetRawText(), Does.Contain("No places found"));
	}

	private static void Dump(UiNode node, string indent)
	{
		TestContext.Out.WriteLine($"{indent}{node.Id} [{node.Type}] {string.Join(" ", node.Properties.Keys)}");
		foreach (var child in node.Children ?? [])
		{
			Dump(child, indent + "  ");
		}
	}

	private static bool IsLocation(UiNode node) => node.Id == "location";

	private static string Describe(UiNode node) =>
		$"{node.Id} {node.Type} " + string.Join(", ", node.Properties.Select(pair => $"{pair.Key}={pair.Value.GetRawText()}"));

	private static UiNode Find(UiNode node, Func<UiNode, bool> match) =>
		match(node) ? node : node.Children.Select(child => FindOrNull(child, match)).FirstOrDefault(found => found is not null)
			?? throw new InvalidOperationException("node not found");

	private static UiNode? FindOrNull(UiNode node, Func<UiNode, bool> match)
	{
		if (match(node))
		{
			return node;
		}

		return node.Children?.Select(child => FindOrNull(child, match)).FirstOrDefault(found => found is not null);
	}

	private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			Task.FromResult(respond(request));
	}

	private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
	{
		public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
	}
}
