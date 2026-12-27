namespace Packer;

internal closed partial record PackEntry
{
    private sealed record IconEntry(AssetManifestIcon Manifest) : PackEntry(Manifest.Id)
    {
        public override void CopyTo(AssetPack pack, AssetPack.Writer writer)
        {
            writer.AddIcon(Id, Manifest.Icon);
        }
    }
}
