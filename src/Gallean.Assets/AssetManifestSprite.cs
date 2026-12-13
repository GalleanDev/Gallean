using System.Text.Json.Serialization;

namespace Gallean.Assets;

public sealed record AssetManifestSprite(
    string Id,
    AssetSpriteMetadata Metadata,
    long Offset,
    int Length,
    IReadOnlyList<AssetTransform> Transforms,
    IReadOnlyList<AssetManifestSpriteLayer> Layers)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BaseId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssetManifestColorTable? ColorTable { get; init; }
}
