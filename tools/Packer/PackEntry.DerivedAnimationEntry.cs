namespace Packer;

internal closed partial record PackEntry
{
    private sealed record DerivedAnimationEntry(AssetManifestAnimation Manifest, string BaseId) : PackEntry(Manifest.Id)
    {
        public override void CopyTo(AssetPack pack, AssetPack.Writer writer)
        {
            writer.AddDerivedAnimation(Id, BaseId, ReadColorTable(pack, Manifest.ColorTable));
        }
    }
}
