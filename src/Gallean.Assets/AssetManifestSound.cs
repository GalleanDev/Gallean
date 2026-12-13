using System.Text.Json.Serialization;

namespace Gallean.Assets;

public sealed record AssetManifestSound(string Id, AssetSoundMetadata Metadata, long Offset, int Length)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BaseId { get; init; }
}
