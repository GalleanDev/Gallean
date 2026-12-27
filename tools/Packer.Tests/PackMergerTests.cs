using Gallean.Common;
using Gallean.Tests.Common;

namespace Packer.Tests;

public sealed class PackMergerTests
{
    private static AssetPack.Writer.EncodedImage MakeImage(byte[] data)
    {
        return new AssetPack.Writer.EncodedImage(2, 2, data);
    }

    private static AssetPack.Writer.EncodedFrame MakeFrame(byte[] data)
    {
        return new AssetPack.Writer.EncodedFrame(new AssetSpriteMetadata(2, 2, 2, 2, 0, 0, Additive: false), MakeImage(data), []);
    }

    private static AssetSound MakeSound(byte[] data)
    {
        return new AssetSound(new AssetSoundMetadata(), AssetStream.FromBytes(data));
    }

    private static string FormatBytes(ReadOnlyMemory<byte> data, long offset)
    {
        return $"[{string.Join(",", [.. data.Span])}]@{offset}";
    }

    private static string FormatSpriteMetadata(AssetSpriteMetadata metadata)
    {
        string blend = metadata.Additive ? "additive" : "-";

        return $"{metadata.Width}x{metadata.Height} px {metadata.PixelWidth}x{metadata.PixelHeight} at {metadata.OffsetX},{metadata.OffsetY} {blend}";
    }

    private static string FormatAnimationMetadata(AssetAnimationMetadata metadata)
    {
        return $"{metadata.FrameCount} frames {metadata.Width}x{metadata.Height} at {metadata.OffsetX},{metadata.OffsetY} trigger {metadata.TriggerFrame},{metadata.SecondTriggerFrame}";
    }

    private static string FormatTransforms(IReadOnlyList<AssetTransform> transforms)
    {
        JoinStringBuilder parts = new(",");

        foreach (AssetTransform transform in transforms)
        {
            parts.Add($"{transform.Type:N}@{transform.Scale}");
        }

        return $"transforms [{parts}]";
    }

    private static string FormatLayers(AssetPack pack, IReadOnlyList<AssetManifestSpriteLayer> layers)
    {
        JoinStringBuilder parts = new(",");

        foreach (AssetManifestSpriteLayer layer in layers)
        {
            parts.Add($"{layer.Type} {layer.PixelWidth}x{layer.PixelHeight} {FormatBytes(pack.ReadSpriteLayer(layer), layer.Offset)}");
        }

        return $"layers [{parts}]";
    }

    private static string FormatColorTable(AssetPack pack, AssetManifestColorTable? colorTable)
    {
        if (colorTable is not null)
        {
            return $" color table {colorTable.Size} {FormatBytes(pack.ReadColorTable(colorTable), colorTable.Offset)}";
        }
        else
        {
            return string.Empty;
        }
    }

    private static string FormatSound(AssetPack pack, AssetManifestSound sound)
    {
        using Stream data = pack.OpenSound(sound).Open();
        using MemoryStream buffer = new();
        data.CopyTo(buffer);

        return $"{FormatBytes(buffer.ToArray(), sound.Offset)} frame {sound.Metadata.AnimationFrame} start {sound.Metadata.StartTime}";
    }

    private static string FormatIcon(AssetIcon icon)
    {
        JoinStringBuilder parts = new(",");

        foreach (AssetIconPath path in icon.Paths)
        {
            parts.Add($"{path.Color} {path.FillRule} {path.Data}");
        }

        return $"{icon.ViewBox} [{parts}]";
    }

    private static List<string> FormatPack(AssetPack pack)
    {
        List<string> rows = [$"{pack.Manifest.CreatedAt:O} {pack.Manifest.CreatedBy} {(pack.Manifest.Sparse ? "sparse" : "base")}"];

        foreach (AssetManifestSprite sprite in pack.Manifest.Sprites)
        {
            if (sprite.BaseId is not null)
            {
                rows.Add($"{sprite.Id} sprite base {sprite.BaseId}{FormatColorTable(pack, sprite.ColorTable)}");
            }
            else
            {
                rows.Add(
                    $"{sprite.Id} sprite {FormatSpriteMetadata(sprite.Metadata)} {FormatBytes(pack.ReadSprite(sprite), sprite.Offset)} " +
                    $"{FormatTransforms(sprite.Transforms)} {FormatLayers(pack, sprite.Layers)}{FormatColorTable(pack, sprite.ColorTable)}");
            }
        }

        foreach (AssetManifestAnimation animation in pack.Manifest.Animations)
        {
            if (animation.BaseId is not null)
            {
                rows.Add($"{animation.Id} animation base {animation.BaseId}{FormatColorTable(pack, animation.ColorTable)}");
            }
            else
            {
                rows.Add($"{animation.Id} animation {FormatAnimationMetadata(animation.Metadata)} {FormatTransforms(animation.Transforms)}{FormatColorTable(pack, animation.ColorTable)}");
            }

            for (int index = 0; index < animation.Frames.Count; index++)
            {
                AssetManifestAnimationFrame frame = animation.Frames[index];

                rows.Add(
                    $"{animation.Id}#{index} {FormatSpriteMetadata(frame.Metadata)} {FormatBytes(pack.ReadAnimationFrame(frame), frame.Offset)} " +
                    $"{FormatLayers(pack, frame.Layers)}");
            }
        }

        foreach (AssetManifestSound sound in pack.Manifest.Sounds)
        {
            if (sound.BaseId is not null)
            {
                rows.Add($"{sound.Id} sound base {sound.BaseId}");
            }
            else
            {
                rows.Add($"{sound.Id} sound {FormatSound(pack, sound)}");
            }
        }

        foreach (AssetManifestIcon icon in pack.Manifest.Icons)
        {
            rows.Add($"{icon.Id} icon {FormatIcon(icon.Icon)}");
        }

        return rows;
    }

    [Test]
    public void DisjointPacksTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("units.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite(
                "unit-face/g000uu7561#mns",
                new AssetPack.Writer.EncodedFrame(
                    new AssetSpriteMetadata(2, 2, 2, 2, 3, 4, Additive: false),
                    MakeImage([1, 2]),
                    [new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, new AssetPack.Writer.EncodedImage(4, 4, new byte[] { 3 }))]),
                [new AssetTransform(new Guid("7638e1d7-13d7-4ed4-abbb-d514797df049"), 2)],
                colorTable: null);

            writer.AddAnimation(
                "battle-unit/g000uu7561/idle/attacker#mns",
                new AssetAnimationMetadata(2, 5, 6, 7, 8, TriggerFrame: 1, SecondTriggerFrame: null),
                [
                    new AssetPack.Writer.EncodedFrame(new AssetSpriteMetadata(2, 2, 2, 2, 7, 8, Additive: true), MakeImage([4, 5]), []),
                    new AssetPack.Writer.EncodedFrame(new AssetSpriteMetadata(2, 2, 2, 2, 9, 10, Additive: true), MakeImage([6]), [])
                ],
                [new AssetTransform(new Guid("b3d1f5a7-6c24-4e93-8f70-2a5c9de41b68"), 1)],
                colorTable: null);

            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("other.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7562#dzieje-nevendaar", MakeFrame([7]), [], colorTable: null);

            writer.AddSound(
                "battle-unit-attack/g000uu7561/0#mns",
                new AssetSound(new AssetSoundMetadata(AnimationFrame: 3, StartTime: TimeSpan.FromMilliseconds(20.0)), AssetStream.FromBytes(new byte[] { 8, 9 })));

            writer.AddIcon("modifier-icon/g040um0237#mns", new AssetIcon(38.4, [new AssetIconPath("M0 0H8V8Z", AssetIconFillRule.EvenOdd, "#6a5a7a")]));
            writer.Complete();
        }

        using AssetPack units = AssetPack.Read(sb.GetPath("units.galleanpack"));
        using AssetPack other = AssetPack.Read(sb.GetPath("other.galleanpack"));

        PackMerger merger = new(units, other, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 5, OverriddenCount: 0)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 3,4 - [1,2]@0 transforms [7638e1d713d74ed4abbbd514797df049@2] layers [Normal 4x4 [3]@2]",
            "unit-face/g000uu7562#dzieje-nevendaar sprite 2x2 px 2x2 at 0,0 - [7]@6 transforms [] layers []",
            "battle-unit/g000uu7561/idle/attacker#mns animation 2 frames 5x6 at 7,8 trigger 1, transforms [b3d1f5a76c244e938f702a5c9de41b68@1]",
            "battle-unit/g000uu7561/idle/attacker#mns#0 2x2 px 2x2 at 7,8 additive [4,5]@3 layers []",
            "battle-unit/g000uu7561/idle/attacker#mns#1 2x2 px 2x2 at 9,10 additive [6]@5 layers []",
            "battle-unit-attack/g000uu7561/0#mns sound [8,9]@7 frame 3 start 00:00:00.0200000",
            "modifier-icon/g040um0237#mns icon 38.4 [#6a5a7a EvenOdd M0 0H8V8Z]"
        ]));
    }

    [Test]
    public void SameKeyTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("older.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([1]), [], colorTable: null);
            writer.AddSprite("unit-face/g000uu7562#mns", MakeFrame([2]), [], colorTable: null);
            writer.AddSound("menu-music", MakeSound([3]));
            writer.AddIcon("modifier-icon/g040um0237#mns", new AssetIcon(24.0, [new AssetIconPath("M1 1Z", AssetIconFillRule.NonZero, "#c0a040")]));
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("newer.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([4]), [], colorTable: null);
            writer.AddSound("menu-music", MakeSound([5]));
            writer.AddIcon("modifier-icon/g040um0237#mns", new AssetIcon(24.0, [new AssetIconPath("M2 2Z", AssetIconFillRule.NonZero, "#c0a040")]));
            writer.Complete();
        }

        using AssetPack older = AssetPack.Read(sb.GetPath("older.galleanpack"));
        using AssetPack newer = AssetPack.Read(sb.GetPath("newer.galleanpack"));

        PackMerger olderFirst = new(older, newer, _ => { });
        PackMerger newerFirst = new(newer, older, _ => { });

        PackMergerResult olderFirstResult = olderFirst.Merge(new PackMergerOptions(sb.GetPath("older-first.galleanpack"), "0.1.0+2d40300"));
        PackMergerResult newerFirstResult = newerFirst.Merge(new PackMergerOptions(sb.GetPath("newer-first.galleanpack"), "0.1.0+2d40300"));

        using AssetPack olderFirstPack = AssetPack.Read(sb.GetPath("older-first.galleanpack"));
        using AssetPack newerFirstPack = AssetPack.Read(sb.GetPath("newer-first.galleanpack"));

        Assert.That(olderFirstResult, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("older-first.galleanpack"), EntryCount: 4, OverriddenCount: 3)));
        Assert.That(newerFirstResult, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("newer-first.galleanpack"), EntryCount: 4, OverriddenCount: 3)));

        Assert.That(FormatPack(olderFirstPack), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7562#mns sprite 2x2 px 2x2 at 0,0 - [2]@0 transforms [] layers []",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 0,0 - [4]@1 transforms [] layers []",
            "menu-music sound [5]@2 frame  start ",
            "modifier-icon/g040um0237#mns icon 24 [#c0a040 NonZero M2 2Z]"
        ]));

        Assert.That(FormatPack(newerFirstPack), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7562#mns sprite 2x2 px 2x2 at 0,0 - [2]@0 transforms [] layers []",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 0,0 - [4]@1 transforms [] layers []",
            "menu-music sound [5]@2 frame  start ",
            "modifier-icon/g040um0237#mns icon 24 [#c0a040 NonZero M2 2Z]"
        ]));
    }

    [Test]
    public void NewerBasePackTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("base.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu0001", MakeFrame([1]), [], colorTable: null);
            writer.AddSprite("unit-face/g000uu0002", MakeFrame([2]), [], colorTable: null);
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("overlay.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu0001", MakeFrame([3]), [], colorTable: null);
            writer.Complete();
        }

        using AssetPack basePack = AssetPack.Read(sb.GetPath("base.galleanpack"));
        using AssetPack overlay = AssetPack.Read(sb.GetPath("overlay.galleanpack"));

        PackMerger merger = new(overlay, basePack, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 2, OverriddenCount: 1)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 base",
            "unit-face/g000uu0002 sprite 2x2 px 2x2 at 0,0 - [2]@0 transforms [] layers []",
            "unit-face/g000uu0001 sprite 2x2 px 2x2 at 0,0 - [3]@1 transforms [] layers []"
        ]));
    }

    [Test]
    public void MultipleBasePacksTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("first.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("second.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.Complete();
        }

        using AssetPack first = AssetPack.Read(sb.GetPath("first.galleanpack"));
        using AssetPack second = AssetPack.Read(sb.GetPath("second.galleanpack"));

        PackMerger merger = new(first, second, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.MultipleBasePacks()));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack"]));
    }

    [Test]
    public void DerivedEntryTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("older.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddDerivedSprite("unit-face/g000uu7562#mns", "unit-face/g000uu7561#mns", new AssetPack.Writer.EncodedColorTable(2, new byte[] { 1, 2 }));
            writer.AddDerivedAnimation("battle-unit/g000uu7562/idle/attacker#mns", "battle-unit/g000uu7561/idle/attacker#mns", colorTable: null);
            writer.AddDerivedSound("battle-music/1#mns", "battle-music/0#mns");
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("newer.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([3]), [], colorTable: null);
            writer.AddAnimation(
                "battle-unit/g000uu7561/idle/attacker#mns",
                new AssetAnimationMetadata(1, 2, 2, 0, 0, TriggerFrame: null, SecondTriggerFrame: null),
                [MakeFrame([4])],
                [],
                colorTable: null);
            writer.AddSound("battle-music/0#mns", MakeSound([5]));
            writer.Complete();
        }

        using AssetPack older = AssetPack.Read(sb.GetPath("older.galleanpack"));
        using AssetPack newer = AssetPack.Read(sb.GetPath("newer.galleanpack"));

        PackMerger merger = new(older, newer, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 6, OverriddenCount: 0)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7562#mns sprite base unit-face/g000uu7561#mns color table 2 [1,2]@0",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 0,0 - [3]@2 transforms [] layers []",
            "battle-unit/g000uu7562/idle/attacker#mns animation base battle-unit/g000uu7561/idle/attacker#mns",
            "battle-unit/g000uu7561/idle/attacker#mns animation 1 frames 2x2 at 0,0 trigger , transforms []",
            "battle-unit/g000uu7561/idle/attacker#mns#0 2x2 px 2x2 at 0,0 - [4]@3 layers []",
            "battle-music/1#mns sound base battle-music/0#mns",
            "battle-music/0#mns sound [5]@4 frame  start "
        ]));
    }

    [Test]
    public void ColorTableTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("older.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([1]), [], new AssetPack.Writer.EncodedColorTable(2, new byte[] { 2, 3 }));
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("newer.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddAnimation(
                "battle-unit/g000uu7561/idle/attacker#mns",
                new AssetAnimationMetadata(1, 2, 2, 0, 0, TriggerFrame: null, SecondTriggerFrame: null),
                [MakeFrame([4])],
                [],
                new AssetPack.Writer.EncodedColorTable(3, new byte[] { 5, 6 }));
            writer.Complete();
        }

        using AssetPack older = AssetPack.Read(sb.GetPath("older.galleanpack"));
        using AssetPack newer = AssetPack.Read(sb.GetPath("newer.galleanpack"));

        PackMerger merger = new(older, newer, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 2, OverriddenCount: 0)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 0,0 - [1]@0 transforms [] layers [] color table 2 [2,3]@1",
            "battle-unit/g000uu7561/idle/attacker#mns animation 1 frames 2x2 at 0,0 trigger , transforms [] color table 3 [5,6]@4",
            "battle-unit/g000uu7561/idle/attacker#mns#0 2x2 px 2x2 at 0,0 - [4]@3 layers []"
        ]));
    }

    [Test]
    public void OverriddenDerivedEntryTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("older.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([1]), [], colorTable: null);
            writer.AddSprite("unit-face/g000uu7562#mns", MakeFrame([2]), [], colorTable: null);
            writer.AddDerivedSprite("unit-face/g000uu7563#mns", "unit-face/g000uu7561#mns", new AssetPack.Writer.EncodedColorTable(2, new byte[] { 3 }));
            writer.AddDerivedSprite("unit-face/g000uu7564#mns", "unit-face/g000uu7561#mns", new AssetPack.Writer.EncodedColorTable(2, new byte[] { 4 }));
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("newer.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([5]), [], colorTable: null);
            writer.AddDerivedSprite("unit-face/g000uu7562#mns", "unit-face/g000uu7561#mns", new AssetPack.Writer.EncodedColorTable(2, new byte[] { 6 }));
            writer.AddSprite("unit-face/g000uu7563#mns", MakeFrame([7]), [], colorTable: null);
            writer.Complete();
        }

        using AssetPack older = AssetPack.Read(sb.GetPath("older.galleanpack"));
        using AssetPack newer = AssetPack.Read(sb.GetPath("newer.galleanpack"));

        PackMerger merger = new(older, newer, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 4, OverriddenCount: 3)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7564#mns sprite base unit-face/g000uu7561#mns color table 2 [4]@0",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 0,0 - [5]@1 transforms [] layers []",
            "unit-face/g000uu7563#mns sprite 2x2 px 2x2 at 0,0 - [7]@2 transforms [] layers []",
            "unit-face/g000uu7562#mns sprite base unit-face/g000uu7561#mns color table 2 [6]@3"
        ]));
    }

    [Test]
    public void MissingBaseTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("older.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddDerivedAnimation(
                "battle-unit/g000uu7561/idle/attacker#mns",
                "battle-unit/g000uu0007/idle/attacker",
                new AssetPack.Writer.EncodedColorTable(3, new byte[] { 1, 2, 3 }));
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("newer.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddDerivedSprite("unit-face/g000uu7561#mns", "unit-face/g000uu0007", colorTable: null);
            writer.AddDerivedSound("battle-music/1#mns", "menu-music");
            writer.Complete();
        }

        using AssetPack older = AssetPack.Read(sb.GetPath("older.galleanpack"));
        using AssetPack newer = AssetPack.Read(sb.GetPath("newer.galleanpack"));

        PackMerger merger = new(older, newer, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 3, OverriddenCount: 0)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7561#mns sprite base unit-face/g000uu0007",
            "battle-unit/g000uu7561/idle/attacker#mns animation base battle-unit/g000uu0007/idle/attacker color table 3 [1,2,3]@0",
            "battle-music/1#mns sound base menu-music"
        ]));
    }

    [Test]
    public void SharedBytesTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("older.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddAnimation(
                "battle-unit/g000uu7561/idle/attacker#mns",
                new AssetAnimationMetadata(3, 2, 2, 0, 0, TriggerFrame: null, SecondTriggerFrame: null),
                [MakeFrame([1, 2, 3]), MakeFrame([4, 5]), MakeFrame([1, 2, 3])],
                [],
                colorTable: null);
            writer.AddSound("battle-music/0#mns", MakeSound([6]));
            writer.AddSound("battle-music/1#mns", MakeSound([6]));
            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("newer.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 3, 3, 4, 5, TimeSpan.Zero), "0.0.9+1c2b3a4"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame([4, 5]), [], colorTable: null);
            writer.AddSprite("unit-face/g000uu7562#mns", MakeFrame([7]), [], colorTable: null);
            writer.Complete();
        }

        using AssetPack older = AssetPack.Read(sb.GetPath("older.galleanpack"));
        using AssetPack newer = AssetPack.Read(sb.GetPath("newer.galleanpack"));

        PackMerger merger = new(older, newer, _ => { });
        PackMergerResult result = merger.Merge(new PackMergerOptions(sb.GetPath("merged.galleanpack"), "0.1.0+2d40300"));

        using AssetPack merged = AssetPack.Read(sb.GetPath("merged.galleanpack"));

        Assert.That(result, Is.EqualTo(new PackMergerResult.Merged(sb.GetPath("merged.galleanpack"), EntryCount: 5, OverriddenCount: 0)));

        Assert.That(FormatPack(merged), Is.EqualTo([
            "2026-01-03T03:04:05.0000000+00:00 0.1.0+2d40300 sparse",
            "unit-face/g000uu7561#mns sprite 2x2 px 2x2 at 0,0 - [4,5]@3 transforms [] layers []",
            "unit-face/g000uu7562#mns sprite 2x2 px 2x2 at 0,0 - [7]@6 transforms [] layers []",
            "battle-unit/g000uu7561/idle/attacker#mns animation 3 frames 2x2 at 0,0 trigger , transforms []",
            "battle-unit/g000uu7561/idle/attacker#mns#0 2x2 px 2x2 at 0,0 - [1,2,3]@0 layers []",
            "battle-unit/g000uu7561/idle/attacker#mns#1 2x2 px 2x2 at 0,0 - [4,5]@3 layers []",
            "battle-unit/g000uu7561/idle/attacker#mns#2 2x2 px 2x2 at 0,0 - [1,2,3]@0 layers []",
            "battle-music/0#mns sound [6]@5 frame  start ",
            "battle-music/1#mns sound [6]@5 frame  start "
        ]));
    }
}
