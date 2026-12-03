using MacroDeck.Ui.Components;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Model.Resources;
using MacroDeck.Ui.Runtime;

namespace AnimatedWeather.Spike;

internal static class SkySpikeView
{
	private sealed record Sample(string Scene, string Icon, string Temperature, string Condition);

	private static readonly Dictionary<string, Sample> _samples = new()
	{
		["rain"] = new("scene_rain_day", "icon_rain", "54°", "Rain"),
		["partly"] = new("scene_partly_day", "icon_partly_cloudy_day", "68°", "Mainly clear"),
		["storm"] = new("scene_storm_night", "icon_thunderstorms_night_rain", "61°", "Thunderstorm"),
	};

	private static readonly string[] _cycle = ["rain", "partly", "storm"];

	// Spike only: AW_SPIKE_CYCLE=1 steps every tile through the samples, one 12 s loop each.
	private static readonly UiState<int> _phase = new(0);
	private static readonly Timer? _cycleTimer = Environment.GetEnvironmentVariable("AW_SPIKE_CYCLE") == "1"
		? new Timer(_ => _phase.Value = (_phase.Value + 1) % _cycle.Length, null, TimeSpan.FromSeconds(12), TimeSpan.FromSeconds(12))
		: null;

	internal static UiElement Build(SkySpikeSettings settings, UiSize padding)
	{
		Sample Current() => _samples[_cycleTimer is not null ? _cycle[_phase.Value] : _samples.ContainsKey(settings.Scene) ? settings.Scene : "rain"];
		static UiValue<UiResource> Art(string name) => SpikeBackdrops.Art[name].Value is { } handle ? UiValue.Of(handle) : UiValue.None<UiResource>();

		return new UiButton
		{
			Key = "sky",
			Background = "#33404f",
			Source = UiValue.Optional(() => Art(Current().Scene)),
			Fit = UiComponentImageFits.Cover,
			Padding = padding,
			Children =
			[
				new UiStack
				{
					Key = "current",
					Direction = UiComponentDirections.Horizontal,
					Justify = UiComponentJustify.SpaceBetween,
					Children =
					[
						new UiStack
						{
							Key = "labels",
							Fill = true,
							Children =
							[
								new UiTextRun { Key = "temperature", Text = UiText.From(() => Current().Temperature), Size = 0.3, Color = "#ffffff" },
								new UiTextRun { Key = "condition", Text = UiText.From(() => Current().Condition), Size = 0.09, Color = "#ffffff" },
							],
						},
						new UiImage { Key = "icon", Source = UiValue.Optional(() => Art(Current().Icon)), Size = 0.42 },
					],
				},
			],
		};
	}
}
