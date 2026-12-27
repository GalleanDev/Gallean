namespace Packer;

internal closed partial record PackEntry(string Id)
{
    public abstract void CopyTo(AssetPack pack, AssetPack.Writer writer);

    public static IEnumerable<PackEntry> EnumerateAll(AssetPack pack)
    {
        foreach (PackImageEntry entry in PackImageEntry.Enumerate(pack))
        {
            yield return entry;
        }

        foreach (AssetManifestSprite sprite in pack.Manifest.Sprites)
        {
            if (sprite.BaseId is not null)
            {
                yield return new DerivedSpriteEntry(sprite, sprite.BaseId);
            }
        }

        foreach (AssetManifestAnimation animation in pack.Manifest.Animations)
        {
            if (animation.BaseId is not null)
            {
                yield return new DerivedAnimationEntry(animation, animation.BaseId);
            }
        }

        foreach (AssetManifestSound sound in pack.Manifest.Sounds)
        {
            if (sound.BaseId is not null)
            {
                yield return new DerivedSoundEntry(sound, sound.BaseId);
            }
            else
            {
                yield return new SoundEntry(sound);
            }
        }

        foreach (AssetManifestIcon icon in pack.Manifest.Icons)
        {
            yield return new IconEntry(icon);
        }
    }

    protected static AssetPack.Writer.EncodedColorTable? ReadColorTable(AssetPack pack, AssetManifestColorTable? colorTable)
    {
        if (colorTable is not null)
        {
            return new AssetPack.Writer.EncodedColorTable(colorTable.Size, pack.ReadColorTable(colorTable));
        }
        else
        {
            return null;
        }
    }
}
