using MacroDeck.Sdk.Ui;
using MacroDeck.Ui.Model.Resources;
using MacroDeck.Ui.Runtime;

namespace AnimatedWeather.Spike;

/// <summary>
/// Stage 2 spike: baked sample scenes and Meteocons icons, registered with Macro Deck once per session.
/// Handles live in states so a widget opened before registration finishes still picks them up.
/// </summary>
internal static class SpikeBackdrops
{
	private static readonly string[] _names =
	[
		"scene_rain_day", "scene_partly_day", "scene_storm_night",
		"icon_rain", "icon_partly_cloudy_day", "icon_thunderstorms_night_rain",
	];

	internal static readonly IReadOnlyDictionary<string, UiState<UiResource?>> Art =
		_names.ToDictionary(name => name, _ => new UiState<UiResource?>(null));

	internal static async Task RegisterAsync(IUiResourceRegistry resources, CancellationToken cancellationToken)
	{
		foreach (var name in _names)
		{
			Art[name].Value = await resources.RegisterAsync(name.Replace('_', '-'), ReadArt(name + ".webp"), "image/webp", cancellationToken);
		}
	}

	private static byte[] ReadArt(string fileName)
	{
		var assembly = typeof(SpikeBackdrops).Assembly;
		var resourceName = Array.Find(assembly.GetManifestResourceNames(),
			name => name.EndsWith("." + fileName, StringComparison.Ordinal))
			?? throw new InvalidOperationException($"Embedded art '{fileName}' is missing.");
		using var stream = assembly.GetManifestResourceStream(resourceName)!;
		using var memory = new MemoryStream();
		stream.CopyTo(memory);
		return memory.ToArray();
	}
}
