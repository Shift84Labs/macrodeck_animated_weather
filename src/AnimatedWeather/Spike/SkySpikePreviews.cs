using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Previews;
using MacroDeck.Ui.Widgets;

namespace AnimatedWeather.Spike;

internal static class SkySpikePreviews
{
	[UiPreview("Sky spike WebP", Profile = UiPreviewProfiles.Widget)]
	public static UiElement Webp() =>
		SkySpikeView.Build(SkySpikeSettings.Default, UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));

	[UiPreview("Sky spike GIF", Profile = UiPreviewProfiles.Widget)]
	public static UiElement Gif() =>
		SkySpikeView.Build(SkySpikeSettings.Default with { Format = "gif" },
			UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));
}
