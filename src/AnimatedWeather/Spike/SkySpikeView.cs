using MacroDeck.Ui.Components;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Model.Resources;
using MacroDeck.Ui.Runtime;

namespace AnimatedWeather.Spike;

internal static class SkySpikeView
{
	private static readonly (string Name, SkySpikeSettings Framing)[] _cycle =
	[
		("cover", SkySpikeSettings.Default),
		("contain", SkySpikeSettings.Default with { Fit = "contain" }),
		("cover zoom 1.5", SkySpikeSettings.Default with { Zoom = 1.5 }),
		("cover offset 0.25,-0.2", SkySpikeSettings.Default with { OffsetX = 0.25, OffsetY = -0.2 }),
	];

	// Spike only: AW_SPIKE_CYCLE=1 steps every tile through the framings above, to compare them on a real client.
	private static readonly UiState<int> _phase = new(0);
	private static readonly Timer? _cycleTimer = Environment.GetEnvironmentVariable("AW_SPIKE_CYCLE") == "1"
		? new Timer(_ => _phase.Value = (_phase.Value + 1) % _cycle.Length, null, TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(6))
		: null;

	internal static UiElement Build(SkySpikeSettings settings, UiSize padding)
	{
		var backdrop = settings.Format == "gif" ? SpikeBackdrops.Gif : SpikeBackdrops.Webp;
		var cycling = _cycleTimer is not null;
		SkySpikeSettings Current() => cycling ? _cycle[_phase.Value].Framing with { Format = settings.Format } : settings;

		return new UiButton
		{
			Key = "sky",
			Background = "#1d4f91",
			Source = UiValue.Optional(() => backdrop.Value is { } handle
				? UiValue.Of(handle)
				: UiValue.None<UiResource>()),
			Fit = UiValue.From(() => Current().Fit == "contain" ? UiComponentImageFits.Contain : UiComponentImageFits.Cover),
			Zoom = UiValue.From(() => Current().Zoom),
			OffsetX = UiValue.From(() => Current().OffsetX),
			OffsetY = UiValue.From(() => Current().OffsetY),
			Padding = padding,
			Children =
			[
				new UiTextRun { Key = "temperature", Text = "72°", Size = 0.3, Color = "#ffffff" },
				new UiTextRun
				{
					Key = "condition",
					Text = UiText.From(() => cycling ? $"{_cycle[_phase.Value].Name} ({settings.Format})" : $"Mainly clear ({settings.Format})"),
					Size = 0.09,
					Color = "#ffffff",
				},
			],
		};
	}
}
