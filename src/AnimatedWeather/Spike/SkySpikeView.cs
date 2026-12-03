using MacroDeck.Ui.Components;
using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Model.Resources;

namespace AnimatedWeather.Spike;

internal static class SkySpikeView
{
	internal static UiElement Build(SkySpikeSettings settings, UiSize padding)
	{
		var backdrop = settings.Format == "gif" ? SpikeBackdrops.Gif : SpikeBackdrops.Webp;

		return new UiButton
		{
			Key = "sky",
			Background = "#1d4f91",
			Source = UiValue.Optional(() => backdrop.Value is { } handle
				? UiValue.Of(handle)
				: UiValue.None<UiResource>()),
			Fit = settings.Fit == "contain" ? UiComponentImageFits.Contain : UiComponentImageFits.Cover,
			Zoom = settings.Zoom,
			OffsetX = settings.OffsetX,
			OffsetY = settings.OffsetY,
			Padding = padding,
			Children =
			[
				new UiTextRun { Key = "temperature", Text = "72°", Size = 0.3, Color = "#ffffff" },
				new UiTextRun { Key = "condition", Text = $"Mainly clear ({settings.Format})", Size = 0.09, Color = "#ffffff" },
			],
		};
	}
}
