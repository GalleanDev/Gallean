namespace Packer;

internal closed partial record PackEntry
{
    private sealed record DerivedSoundEntry(AssetManifestSound Manifest, string BaseId) : PackEntry(Manifest.Id)
    {
        public override void CopyTo(AssetPack pack, AssetPack.Writer writer)
        {
            writer.AddDerivedSound(Id, BaseId);
        }
    }
}
