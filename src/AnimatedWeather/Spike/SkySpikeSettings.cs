using System.Text.Json;

namespace AnimatedWeather.Spike;

/// <summary>The spike widget's stored data, read leniently so a hand-edited JSON value never breaks the tile.</summary>
internal sealed record SkySpikeSettings(string Format, string Fit, double Zoom, double OffsetX, double OffsetY)
{
	internal const string DefaultData = """{"format":"webp","fit":"cover","zoom":1,"offsetX":0,"offsetY":0}""";

	internal const string DataSchema = """
		{
		  "type": "object",
		  "properties": {
			"format": { "type": "string", "enum": ["gif", "webp"] },
			"fit": { "type": "string", "enum": ["cover", "contain"] },
			"zoom": { "type": "number", "minimum": 0.1, "maximum": 4 },
			"offsetX": { "type": "number", "minimum": -1, "maximum": 1 },
			"offsetY": { "type": "number", "minimum": -1, "maximum": 1 },
			"border": { "type": "object" }
		  }
		}
		""";

	internal static readonly SkySpikeSettings Default = new("webp", "cover", 1, 0, 0);

	internal static SkySpikeSettings Read(JsonElement data)
	{
		if (data.ValueKind != JsonValueKind.Object)
		{
			return Default;
		}

		return new SkySpikeSettings(
			ReadString(data, "format", Default.Format),
			ReadString(data, "fit", Default.Fit),
			ReadNumber(data, "zoom", Default.Zoom),
			ReadNumber(data, "offsetX", Default.OffsetX),
			ReadNumber(data, "offsetY", Default.OffsetY));
	}

	private static string ReadString(JsonElement data, string key, string fallback) =>
		data.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : fallback;

	private static double ReadNumber(JsonElement data, string key, double fallback) =>
		data.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : fallback;
}
