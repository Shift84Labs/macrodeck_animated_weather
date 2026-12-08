using MacroDeck.Sdk.Ui;
using MacroDeck.Ui.Model.Resources;
using MacroDeck.Ui.Runtime;
using Serilog;

namespace AnimatedWeather.Art;

/// <summary>
/// Registers baked art with Macro Deck only while a widget shows it. The full set is about 40 MiB against a
/// 48 MiB per-plugin quota, so nothing is registered up front. Art names are paths under Art/ without the
/// extension, such as "scenes/rain_day_768x768" or "icons/clear_day_still".
/// Handles live in states, so a view built before registration finishes picks the picture up when it lands.
/// A handle is never set while <see cref="_gate"/> is held: setting a state takes the view's sync lock, and a
/// rendering view holds that lock while it calls <see cref="Handle"/>, so doing both would deadlock the tile.
/// </summary>
internal sealed class ArtLibrary(ILogger logger) : IDisposable
{
	/// <summary>Held a little after the last widget lets go, so a settings save does not re-upload the scene.</summary>
	private static readonly TimeSpan _releaseDelay = TimeSpan.FromSeconds(60);

	private readonly ILogger _logger = logger.ForContext<ArtLibrary>();
	private readonly Dictionary<string, ArtEntry> _entries = new(StringComparer.Ordinal);
	private readonly Lock _gate = new();
	private IUiResourceRegistry? _registry;

	/// <summary>The attached library, for developer previews, which are static and cannot take services.</summary>
	internal static ArtLibrary? Attached { get; private set; }

	internal void Attach(IUiResourceRegistry registry)
	{
		Attached = this;
		List<ArtEntry> held;
		lock (_gate)
		{
			_registry = registry;
			held = _entries.Values.Where(entry => entry.References > 0).ToList();
		}

		foreach (var entry in held)
		{
			_ = RegisterAsync(entry, registry);
		}
	}

	internal UiState<UiResource?> Handle(string name)
	{
		lock (_gate)
		{
			return Entry(name).Handle;
		}
	}

	/// <summary>Keeps the named art registered until the returned lease is disposed.</summary>
	internal IDisposable Acquire(IEnumerable<string> names)
	{
		var acquired = names.Distinct(StringComparer.Ordinal).ToArray();
		var toRegister = new List<ArtEntry>();
		IUiResourceRegistry? registry;
		lock (_gate)
		{
			registry = _registry;
			foreach (var name in acquired)
			{
				var entry = Entry(name);
				entry.References++;
				entry.PendingRemoval?.Cancel();
				entry.PendingRemoval = null;
				if (entry.Resource is null && !entry.Registering)
				{
					toRegister.Add(entry);
				}
			}
		}

		if (registry is not null)
		{
			foreach (var entry in toRegister)
			{
				_ = RegisterAsync(entry, registry);
			}
		}

		return new ArtLease(this, acquired);
	}

	private void Release(IReadOnlyList<string> names)
	{
		lock (_gate)
		{
			foreach (var name in names)
			{
				var entry = Entry(name);
				if (--entry.References > 0)
				{
					continue;
				}

				var removal = new CancellationTokenSource();
				entry.PendingRemoval = removal;
				_ = RemoveLaterAsync(entry, removal);
			}
		}
	}

	private async Task RemoveLaterAsync(ArtEntry entry, CancellationTokenSource removal)
	{
		IUiResourceRegistry? registry;
		try
		{
			await Task.Delay(_releaseDelay, removal.Token).ConfigureAwait(false);
			long version;
			lock (_gate)
			{
				if (entry.References > 0 || entry.PendingRemoval != removal)
				{
					return;
				}

				entry.PendingRemoval = null;
				entry.Resource = null;
				version = ++entry.Version;
				registry = _registry;
			}

			entry.Publish(null, version);
			if (registry is not null)
			{
				await registry.RemoveAsync(entry.ResourceName).ConfigureAwait(false);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (UiResourceException exception)
		{
			_logger.Debug("Could not release {Art}: {Error}", entry.Name, exception.Message);
		}
		finally
		{
			removal.Dispose();
		}
	}

	private async Task RegisterAsync(ArtEntry entry, IUiResourceRegistry registry)
	{
		lock (_gate)
		{
			if (entry.Registering)
			{
				return;
			}

			entry.Registering = true;
		}

		try
		{
			var handle = await registry.RegisterAsync(entry.ResourceName, ArtFiles.Read(entry.Name), "image/webp").ConfigureAwait(false);
			long? version = null;
			lock (_gate)
			{
				if (entry.References > 0)
				{
					entry.Resource = handle;
					version = ++entry.Version;
				}
			}

			if (version is { } current)
			{
				entry.Publish(handle, current);
			}
		}
		catch (UiResourceException exception)
		{
			_logger.Warning("Could not register {Art} ({Code}): {Error}", entry.Name, exception.ErrorCode, exception.Message);
		}
		catch (IOException exception)
		{
			_logger.Warning("Could not read {Art}: {Error}", entry.Name, exception.Message);
		}
		finally
		{
			lock (_gate)
			{
				entry.Registering = false;
			}
		}
	}

	private ArtEntry Entry(string name)
	{
		if (!_entries.TryGetValue(name, out var entry))
		{
			entry = new ArtEntry(name);
			_entries[name] = entry;
		}

		return entry;
	}

	public void Dispose()
	{
		lock (_gate)
		{
			foreach (var entry in _entries.Values)
			{
				entry.PendingRemoval?.Cancel();
			}
		}
	}

	private sealed class ArtEntry(string name)
	{
		private readonly Lock _publish = new();
		private long _published;

		internal string Name { get; } = name;

		/// <summary>Macro Deck resource names are kebab-case.</summary>
		internal string ResourceName { get; } = name.Replace('/', '-').Replace('_', '-');

		internal UiState<UiResource?> Handle { get; } = new(null);

		/// <summary>The registered picture, guarded by the library lock; <see cref="Handle"/> follows it.</summary>
		internal UiResource? Resource { get; set; }

		/// <summary>Bumped under the library lock on every change, so a late publish cannot undo a newer one.</summary>
		internal long Version { get; set; }

		internal int References { get; set; }
		internal bool Registering { get; set; }
		internal CancellationTokenSource? PendingRemoval { get; set; }

		/// <summary>Sets the handle outside the library lock. No code that holds a view lock takes this one.</summary>
		internal void Publish(UiResource? value, long version)
		{
			lock (_publish)
			{
				if (version <= _published)
				{
					return;
				}

				_published = version;
				Handle.Value = value;
			}
		}
	}

	private sealed class ArtLease(ArtLibrary library, IReadOnlyList<string> names) : IDisposable
	{
		private int _disposed;

		public void Dispose()
		{
			if (Interlocked.Exchange(ref _disposed, 1) == 0)
			{
				library.Release(names);
			}
		}
	}
}

/// <summary>
/// The baked art, shipped as plain files so a multi-platform package carries it once. Installed, the art sits at
/// the package root (packed by "include" in macrodeck-build.json) and the executable two folders down in
/// runtimes/&lt;rid&gt;/; in a development build or a test run it is copied next to the executable.
/// </summary>
internal static class ArtFiles
{
	private static readonly Lazy<string> _root = new(Locate);

	internal static string Root => _root.Value;

	internal static bool Exists(string name) => File.Exists(PathOf(name));

	internal static byte[] Read(string name) => File.ReadAllBytes(PathOf(name));

	/// <summary>Every art name, such as "icons/clear_day_still", for tests and diagnostics.</summary>
	internal static IEnumerable<string> Names() =>
		Directory.EnumerateFiles(Root, "*.webp", SearchOption.AllDirectories)
			.Select(path => Path.GetRelativePath(Root, path)[..^".webp".Length].Replace('\\', '/'))
			.Order(StringComparer.Ordinal);

	private static string PathOf(string name) => Path.Combine(Root, name.Replace('/', Path.DirectorySeparatorChar) + ".webp");

	private static string Locate()
	{
		var beside = Path.Combine(AppContext.BaseDirectory, "Art");
		var packageRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "Art"));
		return Directory.Exists(beside) ? beside : packageRoot;
	}
}
