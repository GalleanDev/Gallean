using System.Text.Json.Serialization;

namespace Gallean.Assets;

public sealed record AssetManifestAnimation(
    string Id,
    AssetAnimationMetadata Metadata,
    IReadOnlyList<AssetManifestAnimationFrame> Frames,
    IReadOnlyList<AssetTransform> Transforms)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BaseId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssetManifestColorTable? ColorTable { get; init; }
}
