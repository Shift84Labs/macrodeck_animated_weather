using AnimatedWeather.Art;
using MacroDeck.Sdk.Ui;
using MacroDeck.Ui.Components;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Model.Resources;
using MacroDeck.Ui.Model.Surfaces;
using MacroDeck.Ui.Runtime;
using NUnit.Framework;
using Serilog;

namespace AnimatedWeather.Tests;

[TestFixture]
public sealed class ArtLibraryTests
{
	/// <summary>
	/// Setting a state takes the view's sync lock, and a view evaluating its lambdas holds that lock while it
	/// asks the library for a handle. The library must never set a handle while holding its own lock, or an
	/// upload finishing during a render deadlocks the tile.
	/// </summary>
	[Test]
	public async Task An_upload_finishing_during_a_render_does_not_deadlock()
	{
		var names = typeof(ArtLibrary).Assembly.GetManifestResourceNames()
			.Where(name => name.StartsWith("AnimatedWeather.Art.icons.", StringComparison.Ordinal))
			.Select(name => "icons/" + name["AnimatedWeather.Art.icons.".Length..^".webp".Length])
			.Take(60)
			.ToArray();
		Assert.That(names, Is.Not.Empty);

		var art = new ArtLibrary(new LoggerConfiguration().CreateLogger());
		art.Attach(new ThreadPoolRegistry());
		var trigger = new UiState<int>(0);
		var root = new UiImage
		{
			Key = "art",
			Source = UiValue.Optional(() =>
			{
				_ = trigger.Value;
				UiResource? last = null;
				foreach (var name in names)
				{
					last = art.Handle(name).Value ?? last;
				}

				return last is null ? UiValue.None<UiResource>() : UiValue.Of(last);
			}),
		};
		// Not a using: after a deadlock, disposing the view would block on the stuck lock and hang the run.
		var view = new UiView(new UiSurface { Kind = UiSurfaceKinds.Widget, SessionMode = UiSessionModes.Shared }, root);

		var stop = new CancellationTokenSource(TimeSpan.FromSeconds(3));
		var render = Task.Run(() =>
		{
			while (!stop.IsCancellationRequested)
			{
				trigger.Value++;
				view.DrainPatches();
			}
		});
		var upload = Task.Run(() =>
		{
			while (!stop.IsCancellationRequested)
			{
				using var lease = art.Acquire(names);
				Thread.Sleep(1);
			}
		});

		var finished = Task.WhenAll(render, upload);
		var winner = await Task.WhenAny(finished, Task.Delay(TimeSpan.FromSeconds(10)));
		Assert.That(winner, Is.SameAs(finished), "the render and upload threads deadlocked");
		view.Dispose();
	}

	/// <summary>Completes every upload on a thread-pool thread, like the real host connection.</summary>
	private sealed class ThreadPoolRegistry : IUiResourceRegistry
	{
		public async Task<UiResource> RegisterAsync(string name, ReadOnlyMemory<byte> content, string mediaType, CancellationToken cancellationToken = default)
		{
			await Task.Yield();
			return new UiResource { ResourceId = name, ContentHash = name, MediaType = mediaType };
		}

		public Task RemoveAsync(string name, CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task<UiResource> GetPluginIconAsync(string a, string b, CancellationToken cancellationToken = default) => throw new NotSupportedException();

		public Task<UiResource> GetIconAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

		public Task<UiResource?> RegisterMusicPlayerArtworkAsync(string a, string b, string c, CancellationToken cancellationToken = default) => throw new NotSupportedException();

		public Task<UiResource?> RegisterMusicPlayerArtworkAsync(string a, string b, string c, int d, CancellationToken cancellationToken = default) => throw new NotSupportedException();
	}
}
