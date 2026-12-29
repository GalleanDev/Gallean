using System.Diagnostics.CodeAnalysis;
using Gallean.Engine.Contracts;

namespace Gallean.Assets;

public sealed class AssetPackSource<TPixels> : IAssetSource<TPixels>
{
    private readonly IAssetDecoder<TPixels> decoder;
    private readonly IReadOnlyList<AssetPack> packs;
    private readonly IReadOnlyDictionary<string, (AssetPack Pack, AssetManifestAnimation Animation)> animations;
    private readonly IReadOnlyDictionary<string, AssetIcon> icons;
    private readonly IReadOnlyDictionary<string, (AssetPack Pack, AssetManifestSound Sound)> sounds;
    private readonly IReadOnlyDictionary<string, (AssetPack Pack, AssetManifestSprite Sprite)> sprites;

    public AssetPackSource(IReadOnlyList<AssetPack> packs, IAssetDecoder<TPixels> decoder)
    {
        this.packs = packs;
        this.decoder = decoder;

        Dictionary<string, (AssetPack, AssetManifestSprite)> spriteLookup = [];
        Dictionary<string, (AssetPack, AssetManifestAnimation)> animationLookup = [];
        Dictionary<string, (AssetPack, AssetManifestSound)> soundLookup = [];
        Dictionary<string, AssetIcon> iconLookup = [];

        foreach (AssetPack pack in packs)
        {
            foreach (AssetManifestSprite sprite in pack.Manifest.Sprites)
            {
                spriteLookup[sprite.Id] = (pack, sprite);
            }

            foreach (AssetManifestAnimation animation in pack.Manifest.Animations)
            {
                animationLookup[animation.Id] = (pack, animation);
            }

            foreach (AssetManifestSound sound in pack.Manifest.Sounds)
            {
                soundLookup[sound.Id] = (pack, sound);
            }

            foreach (AssetManifestIcon icon in pack.Manifest.Icons)
            {
                iconLookup[icon.Id] = icon.Icon;
            }
        }

        foreach (KeyValuePair<string, (AssetPack, AssetManifestSound)> entry in soundLookup.ToArray())
        {
            if (AssetSoundKey.TryParse(entry.Key, null, out AssetSoundKey? key) && key.Language is null)
            {
                foreach (Language language in Enum.GetValues<Language>())
                {
                    AssetSoundKey localizedKey = key with { Language = language };

                    soundLookup.TryAdd(localizedKey.CanonicalId, entry.Value);
                }
            }
        }

        sprites = spriteLookup;
        animations = animationLookup;
        sounds = soundLookup;
        icons = iconLookup;

        ModIds = GetModIds(packs);
    }

    public IReadOnlySet<ModId> ModIds { get; }

    public AssetSprite<TPixels>? TryGetSprite(AssetSpriteKey key)
    {
        if (TryGetBaseSprite(key, out (AssetPack Pack, AssetManifestSprite Sprite) found))
        {
            return decoder.DecodeFrame(key, found.Sprite.Metadata, found.Pack.ReadSprite(found.Sprite));
        }
        else
        {
            return null;
        }
    }

    public AssetSpriteMetadata? TryGetSpriteMetadata(AssetSpriteKey key)
    {
        if (TryGetBaseSprite(key, out (AssetPack Pack, AssetManifestSprite Sprite) found))
        {
            return found.Sprite.Metadata;
        }
        else
        {
            return null;
        }
    }

    public AssetSpriteLayer<TPixels>? TryGetSpriteLayer(AssetSpriteKey key, AssetSpriteLayerType type)
    {
        if (!TryGetBaseSprite(key, out (AssetPack Pack, AssetManifestSprite Sprite) found))
        {
            return null;
        }

        AssetManifestSpriteLayer? layer = FindSpriteLayer(found.Sprite.Layers, type);

        if (layer is null)
        {
            return null;
        }

        return decoder.DecodeLayer(found.Sprite.Metadata, layer.PixelWidth, layer.PixelHeight, found.Pack.ReadSpriteLayer(layer));
    }

    public AssetColorTable<TPixels>? TryGetSpriteColorTable(AssetSpriteKey key)
    {
        if (TryGetEntry(sprites, key, out (AssetPack Pack, AssetManifestSprite Sprite) found) &&
            found.Sprite.ColorTable is not null)
        {
            return decoder.DecodeColorTable(found.Sprite.ColorTable.Size, found.Pack.ReadColorTable(found.Sprite.ColorTable));
        }
        else
        {
            return null;
        }
    }

    public IReadOnlyList<AssetSpriteLayer<TPixels>>? TryGetAnimationLayer(AssetAnimationKey key, AssetSpriteLayerType type)
    {
        if (!TryGetBaseAnimation(key, out (AssetPack Pack, AssetManifestAnimation Animation) found))
        {
            return null;
        }

        Dictionary<(AssetSpriteMetadata Frame, AssetManifestSpriteLayer Layer), AssetSpriteLayer<TPixels>> decoded = [];
        List<AssetSpriteLayer<TPixels>> frames = [];

        foreach (AssetManifestAnimationFrame frame in found.Animation.Frames)
        {
            AssetManifestSpriteLayer? layer = FindSpriteLayer(frame.Layers, type);

            if (layer is null)
            {
                return null;
            }

            if (!decoded.TryGetValue((frame.Metadata, layer), out AssetSpriteLayer<TPixels>? decodedLayer))
            {
                decodedLayer = decoder.DecodeLayer(frame.Metadata, layer.PixelWidth, layer.PixelHeight, found.Pack.ReadSpriteLayer(layer));
                decoded.Add((frame.Metadata, layer), decodedLayer);
            }

            frames.Add(decodedLayer);
        }

        return frames;
    }

    public AssetColorTable<TPixels>? TryGetAnimationColorTable(AssetAnimationKey key)
    {
        if (TryGetEntry(animations, key, out (AssetPack Pack, AssetManifestAnimation Animation) found) &&
            found.Animation.ColorTable is not null)
        {
            return decoder.DecodeColorTable(found.Animation.ColorTable.Size, found.Pack.ReadColorTable(found.Animation.ColorTable));
        }
        else
        {
            return null;
        }
    }

    public AssetAnimation<TPixels>? TryGetAnimation(AssetAnimationKey key)
    {
        if (TryGetBaseAnimation(key, out (AssetPack Pack, AssetManifestAnimation Animation) found))
        {
            Dictionary<(AssetSpriteMetadata Metadata, long Offset, int Length), AssetSprite<TPixels>> decoded = [];
            List<AssetSprite<TPixels>> frames = [];

            foreach (AssetManifestAnimationFrame frame in found.Animation.Frames)
            {
                if (!decoded.TryGetValue((frame.Metadata, frame.Offset, frame.Length), out AssetSprite<TPixels>? decodedFrame))
                {
                    decodedFrame = decoder.DecodeFrame(key, frame.Metadata, found.Pack.ReadAnimationFrame(frame));
                    decoded.Add((frame.Metadata, frame.Offset, frame.Length), decodedFrame);
                }

                frames.Add(decodedFrame);
            }

            return new AssetAnimation<TPixels>(found.Animation.Metadata, frames);
        }
        else
        {
            return null;
        }
    }

    public AssetAnimationMetadata? TryGetAnimationMetadata(AssetAnimationKey key)
    {
        if (TryGetBaseAnimation(key, out (AssetPack Pack, AssetManifestAnimation Animation) found))
        {
            return found.Animation.Metadata;
        }
        else
        {
            return null;
        }
    }

    public AssetSprite<TPixels>? TryGetAnimationFrame(AssetAnimationKey key, int index)
    {
        if (TryGetBaseAnimation(key, out (AssetPack Pack, AssetManifestAnimation Animation) found))
        {
            if (index >= 0 && index < found.Animation.Frames.Count)
            {
                AssetManifestAnimationFrame frame = found.Animation.Frames[index];

                return decoder.DecodeFrame(key, frame.Metadata, found.Pack.ReadAnimationFrame(frame));
            }
            else
            {
                return null;
            }
        }
        else
        {
            return null;
        }
    }

    public AssetSound? TryGetSound(AssetSoundKey key)
    {
        if (TryGetBaseSound(key, out (AssetPack Pack, AssetManifestSound Sound) found))
        {
            return new AssetSound(found.Sound.Metadata, found.Pack.OpenSound(found.Sound));
        }
        else
        {
            return null;
        }
    }

    public AssetSoundMetadata? TryGetSoundMetadata(AssetSoundKey key)
    {
        if (TryGetBaseSound(key, out (AssetPack Pack, AssetManifestSound Sound) found))
        {
            return found.Sound.Metadata;
        }
        else
        {
            return null;
        }
    }

    public AssetIcon? TryGetIcon(AssetIconKey key)
    {
        if (TryGetEntry(icons, key, out AssetIcon? icon))
        {
            return icon;
        }
        else
        {
            return null;
        }
    }

    public AssetStream? TryGetStream(AssetKey key)
    {
        if (TryGetBaseSprite(key, out (AssetPack Pack, AssetManifestSprite Sprite) sprite))
        {
            return sprite.Pack.OpenSprite(sprite.Sprite);
        }

        if (key is AssetSoundKey soundKey && TryGetBaseSound(soundKey, out (AssetPack Pack, AssetManifestSound Sound) sound))
        {
            return sound.Pack.OpenSound(sound.Sound);
        }

        return null;
    }

    public void Dispose()
    {
        foreach (AssetPack pack in packs)
        {
            pack.Dispose();
        }
    }

    private static HashSet<ModId> GetModIds(IReadOnlyList<AssetPack> packs)
    {
        HashSet<ModId> modIds = [];

        foreach (AssetPack pack in packs)
        {
            foreach (AssetManifestSprite sprite in pack.Manifest.Sprites)
            {
                if (AssetSpriteKey.TryParse(sprite.Id, null, out AssetSpriteKey? key) && key.ModId is { } modId)
                {
                    modIds.Add(modId);
                }
            }

            foreach (AssetManifestAnimation animation in pack.Manifest.Animations)
            {
                if (AssetAnimationKey.TryParse(animation.Id, null, out AssetAnimationKey? key) && key.ModId is { } modId)
                {
                    modIds.Add(modId);
                }
            }

            foreach (AssetManifestSound sound in pack.Manifest.Sounds)
            {
                if (AssetSoundKey.TryParse(sound.Id, null, out AssetSoundKey? key) && key.ModId is { } modId)
                {
                    modIds.Add(modId);
                }
            }

            foreach (AssetManifestIcon icon in pack.Manifest.Icons)
            {
                if (AssetIconKey.TryParse(icon.Id, null, out AssetIconKey? key) && key.ModId is { } modId)
                {
                    modIds.Add(modId);
                }
            }
        }

        return modIds;
    }

    private bool TryGetBaseSprite(AssetKey key, out (AssetPack Pack, AssetManifestSprite Sprite) found)
    {
        if (!TryGetEntry(sprites, key, out found))
        {
            return false;
        }

        if (found.Sprite.BaseId is not null)
        {
            return sprites.TryGetValue(found.Sprite.BaseId, out found) && found.Sprite.BaseId is null;
        }
        else
        {
            return true;
        }
    }

    private bool TryGetBaseAnimation(AssetKey key, out (AssetPack Pack, AssetManifestAnimation Animation) found)
    {
        if (!TryGetEntry(animations, key, out found))
        {
            return false;
        }

        if (found.Animation.BaseId is not null)
        {
            return animations.TryGetValue(found.Animation.BaseId, out found) && found.Animation.BaseId is null;
        }
        else
        {
            return true;
        }
    }

    private bool TryGetBaseSound(AssetSoundKey key, out (AssetPack Pack, AssetManifestSound Sound) found)
    {
        if (!TryGetEntry(sounds, key, out found))
        {
            return false;
        }

        if (found.Sound.BaseId is not null)
        {
            return sounds.TryGetValue(GetBaseSoundId(key, found.Sound.BaseId), out found) && found.Sound.BaseId is null;
        }
        else
        {
            return true;
        }
    }

    private static string GetBaseSoundId(AssetSoundKey key, string baseId)
    {
        if (key.Language is not null &&
            AssetSoundKey.TryParse(baseId, null, out AssetSoundKey? baseKey) &&
            baseKey.Language is null)
        {
            AssetSoundKey localizedBaseKey = baseKey with { Language = key.Language };

            return localizedBaseKey.CanonicalId;
        }
        else
        {
            return baseId;
        }
    }

    private static bool TryGetEntry<TEntry>(
        IReadOnlyDictionary<string, TEntry> entries,
        AssetKey key,
        [MaybeNullWhen(false)] out TEntry entry)
    {
        if (entries.TryGetValue(key.CanonicalId, out entry))
        {
            return true;
        }

        if (key.ModId is not null &&
            entries.TryGetValue((key with { ModId = null }).CanonicalId, out entry))
        {
            return true;
        }

        return false;
    }

    private static AssetManifestSpriteLayer? FindSpriteLayer(IReadOnlyList<AssetManifestSpriteLayer> layers, AssetSpriteLayerType type)
    {
        foreach (AssetManifestSpriteLayer candidate in layers)
        {
            if (candidate.Type == type)
            {
                return candidate;
            }
        }

        return null;
    }
}
