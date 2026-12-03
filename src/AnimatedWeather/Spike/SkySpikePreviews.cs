using MacroDeck.Ui.Dsl;
using MacroDeck.Ui.Previews;
using MacroDeck.Ui.Widgets;

namespace AnimatedWeather.Spike;

internal static class SkySpikePreviews
{
	[UiPreview("Rain", Profile = UiPreviewProfiles.Widget)]
	public static UiElement Rain() =>
		SkySpikeView.Build(SkySpikeSettings.Default, UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));

	[UiPreview("Storm", Profile = UiPreviewProfiles.Widget)]
	public static UiElement Storm() =>
		SkySpikeView.Build(SkySpikeSettings.Default with { Scene = "storm" },
			UiWidgetSafeArea.LengthFor(UiWidgetSafeArea.DefaultCornerRadius));
}
