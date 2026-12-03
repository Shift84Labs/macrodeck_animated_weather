using System.Text.Json;

namespace AnimatedWeather.Spike;

/// <summary>The spike widget's stored data, read leniently so a hand-edited JSON value never breaks the tile.</summary>
internal sealed record SkySpikeSettings(string Scene)
{
	internal const string DefaultData = """{"scene":"rain"}""";

	internal const string DataSchema = """
		{
		  "type": "object",
		  "properties": {
			"scene": { "type": "string", "enum": ["rain", "partly", "storm"] },
			"border": { "type": "object" }
		  }
		}
		""";

	internal static readonly SkySpikeSettings Default = new("rain");

	internal static SkySpikeSettings Read(JsonElement data) =>
		data.ValueKind == JsonValueKind.Object
		&& data.TryGetProperty("scene", out var value)
		&& value.ValueKind == JsonValueKind.String
			? new SkySpikeSettings(value.GetString()!)
			: Default;
}
