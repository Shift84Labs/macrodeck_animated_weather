using MacroDeck.Sdk.Ui;
using MacroDeck.Ui.Model.Resources;
using MacroDeck.Ui.Runtime;

namespace AnimatedWeather.Spike;

/// <summary>
/// Stage 2 spike: the two encodings of one animated sky, registered with Macro Deck once per session.
/// Registered handles live in states so a widget opened before registration finishes still picks them up.
/// </summary>
internal static class SpikeBackdrops
{
	internal static readonly UiState<UiResource?> Gif = new(null);
	internal static readonly UiState<UiResource?> Webp = new(null);

	internal static async Task RegisterAsync(IUiResourceRegistry resources, CancellationToken cancellationToken)
	{
		Gif.Value = await resources.RegisterAsync("spike-sky-gif", ReadArt("spike_sky.gif"), "image/gif", cancellationToken);
		Webp.Value = await resources.RegisterAsync("spike-sky-webp", ReadArt("spike_sky.webp"), "image/webp", cancellationToken);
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
