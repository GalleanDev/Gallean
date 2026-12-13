namespace Packer;

internal closed partial record PackEntry
{
    private sealed record DerivedSpriteEntry(AssetManifestSprite Manifest, string BaseId) : PackEntry(Manifest.Id)
    {
        public override void CopyTo(AssetPack pack, AssetPack.Writer writer)
        {
            writer.AddDerivedSprite(Id, BaseId, ReadColorTable(pack, Manifest.ColorTable));
        }
    }
}
