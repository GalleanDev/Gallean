using System.Buffers.Binary;
using Gallean.Common;
using Gallean.Engine.Contracts;
using Gallean.Tests.Common;

namespace Gallean.Assets.Tests;

public sealed class AssetPackTests
{
    private sealed class NullDecoder : IAssetDecoder<ReadOnlyMemory<byte>>, IStaticInstance<NullDecoder>
    {
        public AssetSprite DecodeFrame(AssetKey key, AssetSpriteMetadata metadata, ReadOnlyMemory<byte> data)
        {
            return new AssetSprite(metadata, data);
        }

        public AssetSpriteLayer DecodeLayer(AssetSpriteMetadata frame, int pixelWidth, int pixelHeight, ReadOnlyMemory<byte> data)
        {
            return new AssetSpriteLayer(pixelWidth, pixelHeight, data);
        }

        public AssetColorTable DecodeColorTable(int size, ReadOnlyMemory<byte> data)
        {
            return new AssetColorTable(size, data);
        }
    }

    private sealed class CountingDecoder : IAssetDecoder<int>
    {
        private int count;

        public AssetSprite<int> DecodeFrame(AssetKey key, AssetSpriteMetadata metadata, ReadOnlyMemory<byte> data)
        {
            return new AssetSprite<int>(metadata, count++);
        }

        public AssetSpriteLayer<int> DecodeLayer(AssetSpriteMetadata frame, int pixelWidth, int pixelHeight, ReadOnlyMemory<byte> data)
        {
            return new AssetSpriteLayer<int>(pixelWidth, pixelHeight, count++);
        }

        public AssetColorTable<int> DecodeColorTable(int size, ReadOnlyMemory<byte> data)
        {
            return new AssetColorTable<int>(size, count++);
        }
    }

    private static string FormatSpriteMetadata(AssetSpriteMetadata metadata)
    {
        return $"{metadata.Width}x{metadata.Height} px {metadata.PixelWidth}x{metadata.PixelHeight} @{metadata.OffsetX},{metadata.OffsetY} {(metadata.Additive ? "additive" : "-")}";
    }

    private static string FormatSpriteLayer(AssetSpriteLayer layer)
    {
        string bytes = string.Join(",", [.. layer.Pixels.Span]);

        return $"px {layer.PixelWidth}x{layer.PixelHeight} [{bytes}]";
    }

    private static string FormatSprite(AssetSprite sprite)
    {
        string bytes = string.Join(",", [.. sprite.Pixels.Span]);

        return $"{FormatSpriteMetadata(sprite.Metadata)} [{bytes}]";
    }

    private static string FormatTransforms(IReadOnlyList<AssetTransform> transforms)
    {
        if (transforms.Count == 0)
        {
            return string.Empty;
        }

        JoinStringBuilder parts = new(",");

        foreach (AssetTransform transform in transforms)
        {
            parts.Add($"{transform.Type:N}@{transform.Scale}");
        }

        return $" transforms {parts}";
    }

    private static string FormatSpriteLayers(AssetPack pack, IReadOnlyList<AssetManifestSpriteLayer> layers)
    {
        if (layers.Count == 0)
        {
            return string.Empty;
        }

        JoinStringBuilder parts = new(" ");

        foreach (AssetManifestSpriteLayer layer in layers)
        {
            string bytes = string.Join(",", [.. pack.ReadSpriteLayer(layer).Span]);

            parts.Add($"{layer.Type} px {layer.PixelWidth}x{layer.PixelHeight} [{bytes}]");
        }

        return $" layers {parts}";
    }

    private static List<string> FormatPack(AssetPack pack)
    {
        List<string> rows = [];

        foreach (AssetManifestSprite sprite in pack.Manifest.Sprites)
        {
            string bytes = string.Join(",", [.. pack.ReadSprite(sprite).Span]);

            rows.Add(
                $"{sprite.Id} sprite {FormatSpriteMetadata(sprite.Metadata)} [{bytes}]" +
                $"{FormatTransforms(sprite.Transforms)}{FormatSpriteLayers(pack, sprite.Layers)}");
        }

        foreach (AssetManifestAnimation animation in pack.Manifest.Animations)
        {
            rows.Add($"{animation.Id} animation {animation.Metadata.FrameCount} {animation.Metadata.Width}x{animation.Metadata.Height} @{animation.Metadata.OffsetX},{animation.Metadata.OffsetY}{FormatTransforms(animation.Transforms)}");

            for (int index = 0; index < animation.Frames.Count; index++)
            {
                AssetManifestAnimationFrame frame = animation.Frames[index];
                string bytes = string.Join(",", [.. pack.ReadAnimationFrame(frame).Span]);

                rows.Add($"{animation.Id}#{index} {FormatSpriteMetadata(frame.Metadata)} [{bytes}]{FormatSpriteLayers(pack, frame.Layers)}");
            }
        }

        foreach (AssetManifestSound sound in pack.Manifest.Sounds)
        {
            string bytes = string.Join(",", ReadAll(pack.OpenSound(sound)));

            rows.Add($"{sound.Id} sound [{bytes}]");
        }

        return rows;
    }

    private static string FormatColorTable(AssetColorTable colorTable)
    {
        string bytes = string.Join(",", [.. colorTable.Pixels.Span]);

        return $"{colorTable.Size} [{bytes}]";
    }

    private static string FormatDerived(AssetPack pack, string id, string? baseId, AssetManifestColorTable? colorTable)
    {
        if (colorTable is not null)
        {
            string bytes = string.Join(",", [.. pack.ReadColorTable(colorTable).Span]);

            return $"{id} base {baseId} color table {colorTable.Size} [{bytes}]";
        }
        else
        {
            return $"{id} base {baseId}";
        }
    }

    private static List<string> FormatDerived(AssetPack pack)
    {
        List<string> rows = [];

        foreach (AssetManifestSprite sprite in pack.Manifest.Sprites)
        {
            rows.Add($"sprite {FormatDerived(pack, sprite.Id, sprite.BaseId, sprite.ColorTable)}");
        }

        foreach (AssetManifestAnimation animation in pack.Manifest.Animations)
        {
            rows.Add($"animation {FormatDerived(pack, animation.Id, animation.BaseId, animation.ColorTable)}");
        }

        foreach (AssetManifestSound sound in pack.Manifest.Sounds)
        {
            rows.Add($"sound {FormatDerived(pack, sound.Id, sound.BaseId, colorTable: null)}");
        }

        return rows;
    }

    private static byte[] ReadAll(AssetStream stream)
    {
        using Stream data = stream.Open();
        using MemoryStream buffer = new();
        data.CopyTo(buffer);

        return buffer.ToArray();
    }

    private static AssetPack.Writer.EncodedImage MakeImage(int pixelWidth, int pixelHeight, byte[] data)
    {
        return new AssetPack.Writer.EncodedImage(pixelWidth, pixelHeight, data);
    }

    private static AssetPack.Writer.EncodedColorTable MakeColorTable(int size, byte[] data)
    {
        return new AssetPack.Writer.EncodedColorTable(size, data);
    }

    private static AssetPack.Writer.EncodedFrame MakeFrame(AssetSpriteMetadata metadata, AssetPack.Writer.EncodedImage image)
    {
        return new AssetPack.Writer.EncodedFrame(metadata, image, []);
    }

    private static AssetSound MakeSound(byte[] data)
    {
        return new AssetSound(new AssetSoundMetadata(), AssetStream.FromBytes(data));
    }

    private static string FormatIcon(AssetIcon icon)
    {
        IEnumerable<string> paths = icon.Paths.Select(path => $"{path.Color} {path.FillRule} {path.Data}");

        return $"{icon.ViewBox} - [{string.Join(", ", paths)}]";
    }

    [Test]
    public void RoundTripTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                "ground/human/0/0",
                MakeFrame(
                    new AssetSpriteMetadata(10, 12, PixelWidth: 0, PixelHeight: 0, 5, 6, Additive: false),
                    MakeImage(10, 12, [1, 2, 3])),
                [new AssetTransform(new Guid("11111111-1111-1111-1111-111111111111"), 1)],
                colorTable: null);

            writer.AddAnimation("water/0/0", new AssetAnimationMetadata(2, 20, 24, -2, -3, null, null), [
                MakeFrame(
                    new AssetSpriteMetadata(8, 8, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false),
                    MakeImage(8, 8, [4, 5])),
                MakeFrame(
                    new AssetSpriteMetadata(8, 8, PixelWidth: 0, PixelHeight: 0, 1, 2, Additive: true),
                    MakeImage(32, 32, [6, 7, 8, 9]))
            ], [
                new AssetTransform(new Guid("22222222-2222-2222-2222-222222222222"), 1),
                new AssetTransform(new Guid("33333333-3333-3333-3333-333333333333"), 4)
            ], colorTable: null);

            writer.AddSound("battle-unit-attack/x/0", MakeSound([7, 7]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));

        Assert.That(pack.Manifest.CreatedAt, Is.EqualTo(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)));
        Assert.That(pack.Manifest.CreatedBy, Is.EqualTo("0.1.0+2d40300"));
        Assert.That(pack.Manifest.Sparse, Is.False);
        Assert.That(FormatPack(pack), Is.EqualTo([
            "ground/human/0/0 sprite 10x12 px 10x12 @5,6 - [1,2,3] transforms 11111111111111111111111111111111@1",
            "water/0/0 animation 2 20x24 @-2,-3 transforms 22222222222222222222222222222222@1,33333333333333333333333333333333@4",
            "water/0/0#0 8x8 px 8x8 @0,0 - [4,5]",
            "water/0/0#1 8x8 px 32x32 @1,2 additive [6,7,8,9]",
            "battle-unit-attack/x/0 sound [7,7]"
        ]));

        AssetManifestSound sound = pack.Manifest.Sounds[0];
        Assert.That(ReadAll(pack.OpenSound(sound)), Is.EqualTo(new byte[] { 7, 7 }));
    }

    [Test]
    public void LayerRoundTripTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteMetadata spriteMetadata = new(8, 8, PixelWidth: 0, PixelHeight: 0, 3, 4, Additive: false);
        AssetSpriteMetadata frameMetadata = new(6, 6, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                "unit-face/x",
                new AssetPack.Writer.EncodedFrame(spriteMetadata, MakeImage(16, 16, [1, 2]), [
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(8, 8, [3, 4]))
                ]),
                [],
                colorTable: null);

            writer.AddAnimation(
                "battle-unit/x/idle/attacker",
                new AssetAnimationMetadata(1, 6, 6, 0, 0, null, null),
                [
                    new AssetPack.Writer.EncodedFrame(frameMetadata, MakeImage(6, 6, [6, 7]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(6, 6, [8]))
                    ])
                ],
                [],
                colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));

        Assert.That(FormatPack(pack), Is.EqualTo([
            "unit-face/x sprite 8x8 px 16x16 @3,4 - [1,2] layers Normal px 8x8 [3,4]",
            "battle-unit/x/idle/attacker animation 1 6x6 @0,0",
            "battle-unit/x/idle/attacker#0 6x6 px 6x6 @0,0 - [6,7] layers Normal px 6x6 [8]"
        ]));
        Assert.That(File.ReadAllText(sb.GetPath("test.galleanpack")), Does.Contain("\"Type\":\"Normal\""));
    }

    [Test]
    public void LayerByKeyTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteKey spriteKey = new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = null };
        AssetSpriteKey plainSpriteKey = new AssetSpriteKey.Ground(WorldMapTerrain.Elf) { ModId = null };
        AssetAnimationKey animationKey = new AssetAnimationKey.Water { ModId = null };
        AssetAnimationKey partialAnimationKey = new AssetAnimationKey.MountainRemoveEffect(1) { ModId = null };
        AssetSpriteMetadata metadata = new(4, 4, PixelWidth: 0, PixelHeight: 0, 1, 2, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                spriteKey.CanonicalId,
                new AssetPack.Writer.EncodedFrame(metadata, MakeImage(8, 8, [1]), [
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(4, 4, [2, 3]))
                ]),
                [],
                colorTable: null);

            writer.AddSprite(plainSpriteKey.CanonicalId, new AssetPack.Writer.EncodedFrame(metadata, MakeImage(8, 8, [9]), []), [], colorTable: null);

            writer.AddAnimation(
                animationKey.CanonicalId,
                new AssetAnimationMetadata(2, 4, 4, 0, 0, null, null),
                [
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [4]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [5]))
                    ]),
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [7]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [8]))
                    ])
                ],
                [],
                colorTable: null);

            writer.AddAnimation(
                partialAnimationKey.CanonicalId,
                new AssetAnimationMetadata(2, 4, 4, 0, 0, null, null),
                [
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [10]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [11]))
                    ]),
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [12]), [])
                ],
                [],
                colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack], NullDecoder.Instance);

        AssetSpriteLayer normal = Assert.NotNull(source.TryGetSpriteLayer(spriteKey, AssetSpriteLayerType.Normal));

        Assert.That(FormatSpriteLayer(normal), Is.EqualTo("px 4x4 [2,3]"));
        Assert.That(source.TryGetSpriteLayer(plainSpriteKey, AssetSpriteLayerType.Normal), Is.Null);

        IReadOnlyList<AssetSpriteLayer> frames = Assert.NotNull(
            source.TryGetAnimationLayer(animationKey, AssetSpriteLayerType.Normal));

        List<string> rows = [];

        foreach (AssetSpriteLayer frame in frames)
        {
            rows.Add(FormatSpriteLayer(frame));
        }

        Assert.That(rows, Is.EqualTo(["px 2x2 [5]", "px 2x2 [8]"]));
        Assert.That(source.TryGetAnimationLayer(partialAnimationKey, AssetSpriteLayerType.Normal), Is.Null);
    }

    [Test]
    public void DuplicateLayerTest()
    {
        using Sandbox sb = Sandbox.Create();

        using AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300");

        AssetSpriteMetadata metadata = new(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        Assert.That(
            () => writer.AddSprite(
                "unit-face/x",
                new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [1]), [
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(4, 4, [2])),
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(4, 4, [3]))
                ]),
                [],
                colorTable: null),
            Throws.ArgumentException);
    }

    [Test]
    public void NonUniformLayerSizeTest()
    {
        using Sandbox sb = Sandbox.Create();

        using AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300");

        AssetSpriteMetadata metadata = new(8, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        Assert.That(
            () => writer.AddSprite(
                "unit-face/x",
                new AssetPack.Writer.EncodedFrame(metadata, MakeImage(8, 4, [1]), [
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(8, 16, [2]))
                ]),
                [],
                colorTable: null),
            Throws.ArgumentException);
    }

    [Test]
    public void TriggerFrameTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetAnimationMetadata metadata = new(FrameCount: 46, Width: 108, Height: 314, OffsetX: -52, OffsetY: -284, 39, null);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation(
                "world-spell-effect/g000ss0008/under/0",
                metadata with { FrameCount = 1 },
                [MakeFrame(new AssetSpriteMetadata(8, 8, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(8, 8, [1, 2]))],
                [],
                colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));

        Assert.That(pack.Manifest.Animations[0].Metadata, Is.EqualTo(metadata with { FrameCount = 1 }));
    }

    [Test]
    public void AnimationFrameTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetAnimationKey key = new AssetAnimationKey.BriefingVideo(new ScenarioId("S108SC0000")) { ModId = null };
        AssetAnimationKey missingKey = new AssetAnimationKey.BriefingVideo(new ScenarioId("S109SC0000")) { ModId = null };

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation(key.CanonicalId, new AssetAnimationMetadata(2, 8, 8, 0, 0, null, null), [
                MakeFrame(
                    new AssetSpriteMetadata(8, 8, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false),
                    MakeImage(8, 8, [4, 5])),
                MakeFrame(
                    new AssetSpriteMetadata(8, 8, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false),
                    MakeImage(16, 16, [6, 7, 8]))
            ], [], colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack], NullDecoder.Instance);

        AssetSprite first = Assert.NotNull(source.TryGetAnimationFrame(key, 0));
        AssetSprite second = Assert.NotNull(source.TryGetAnimationFrame(key, 1));

        Assert.That(FormatSprite(first), Is.EqualTo("8x8 px 8x8 @0,0 - [4,5]"));
        Assert.That(FormatSprite(second), Is.EqualTo("8x8 px 16x16 @0,0 - [6,7,8]"));
        Assert.That(source.TryGetAnimationFrame(key, 2), Is.Null);
        Assert.That(source.TryGetAnimationFrame(key, -1), Is.Null);
        Assert.That(source.TryGetAnimationFrame(missingKey, 0), Is.Null);
    }

    [Test]
    public void DeduplicateFramesTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation("battle-unit/x/idle/attacker", new AssetAnimationMetadata(1, 4, 4, 0, 0, null, null), [MakeFrame(new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [9, 9, 9]))], [], colorTable: null);
            writer.AddAnimation("battle-unit/x/attack/attacker", new AssetAnimationMetadata(1, 4, 4, 0, 0, null, null), [MakeFrame(new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [9, 9, 9]))], [], colorTable: null);
            writer.AddSprite("unit-face/x", MakeFrame(new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [9, 9, 9])), [], colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetManifestAnimationFrame first = pack.Manifest.Animations[0].Frames[0];
        AssetManifestAnimationFrame second = pack.Manifest.Animations[1].Frames[0];
        AssetManifestSprite sprite = pack.Manifest.Sprites[0];

        Assert.That(second.Offset, Is.EqualTo(first.Offset));
        Assert.That(sprite.Offset, Is.EqualTo(first.Offset));
        Assert.That(pack.ReadAnimationFrame(second).ToArray(), Is.EqualTo(new byte[] { 9, 9, 9 }));
        Assert.That(pack.ReadSprite(sprite).ToArray(), Is.EqualTo(new byte[] { 9, 9, 9 }));
    }

    [Test]
    public void DeduplicateSoundsTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation("battle-unit/x/idle/attacker", new AssetAnimationMetadata(1, 4, 4, 0, 0, null, null), [MakeFrame(new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [9, 9, 9]))], [], colorTable: null);

            writer.AddSound("battle-unit-attack/x/0", MakeSound([8, 8, 8]));
            writer.AddSound("battle-unit-attack/x/1", MakeSound([8, 8, 8]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetManifestSound first = pack.Manifest.Sounds[0];
        AssetManifestSound second = pack.Manifest.Sounds[1];

        Assert.That(pack.Manifest.Sounds, Is.EqualTo([
            first with { Id = "battle-unit-attack/x/0", Metadata = new AssetSoundMetadata() },
            first with { Id = "battle-unit-attack/x/1", Metadata = new AssetSoundMetadata() }
        ]));
        Assert.That(second.Offset, Is.EqualTo(first.Offset));
        Assert.That(ReadAll(pack.OpenSound(second)), Is.EqualTo(new byte[] { 8, 8, 8 }));
    }

    [Test]
    public void EmptyAssetsTest()
    {
        using Sandbox sb = Sandbox.Create();

        using AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300");

        AssetPack.Writer.EncodedFrame frame = MakeFrame(
            new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [1]));

        Assert.That(() => writer.AddAnimation("water/0/0", new AssetAnimationMetadata(0, 4, 4, 0, 0, null, null), [], [], colorTable: null), Throws.ArgumentException);
        Assert.That(() => writer.AddAnimation("water/0/0", new AssetAnimationMetadata(2, 4, 4, 0, 0, null, null), [frame], [], colorTable: null), Throws.ArgumentException);
    }

    [Test]
    public void NonUniformPixelSizeTest()
    {
        using Sandbox sb = Sandbox.Create();

        using AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300");

        Assert.That(
            () => writer.AddSprite("unit-face/x", MakeFrame(new AssetSpriteMetadata(8, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(16, 12, [1])), [], colorTable: null),
            Throws.ArgumentException);
        Assert.That(
            () => writer.AddAnimation(
                "water/0/0",
                new AssetAnimationMetadata(1, 8, 4, 0, 0, null, null),
                [MakeFrame(new AssetSpriteMetadata(8, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(8, 16, [1]))],
                [],
                colorTable: null),
            Throws.ArgumentException);
    }

    [Test]
    public void MissingAssetsTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack], NullDecoder.Instance);
        AssetSpriteKey spriteKey = new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = null };
        AssetAnimationKey animationKey = new AssetAnimationKey.Water { ModId = null };
        AssetSoundKey soundKey = new AssetSoundKey.BattleUnitAttack(new UnitDefinitionId("g000uu0001"), Variant: 0) { ModId = null };

        Assert.That(source.TryGetSprite(spriteKey), Is.Null);
        Assert.That(source.TryGetSpriteMetadata(spriteKey), Is.Null);
        Assert.That(source.TryGetAnimation(animationKey), Is.Null);
        Assert.That(source.TryGetAnimationMetadata(animationKey), Is.Null);
        Assert.That(source.TryGetSound(soundKey), Is.Null);
        Assert.That(source.TryGetStream(spriteKey), Is.Null);
        Assert.That(source.TryGetStream(animationKey), Is.Null);
        Assert.That(source.TryGetStream(soundKey), Is.Null);
    }

    [Test]
    public void StreamByKeyTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteKey spriteKey = new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = null };
        AssetAnimationKey animationKey = new AssetAnimationKey.Water { ModId = null };
        AssetSoundKey soundKey = new AssetSoundKey.BattleUnitAttack(new UnitDefinitionId("g000uu0001"), Variant: 0) { ModId = null };

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                spriteKey.CanonicalId,
                MakeFrame(new AssetSpriteMetadata(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(10, 12, [1, 2, 3])),
                [],
                colorTable: null);

            writer.AddAnimation(
                animationKey.CanonicalId,
                new AssetAnimationMetadata(1, 8, 8, 0, 0, null, null),
                [MakeFrame(new AssetSpriteMetadata(8, 8, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(8, 8, [4, 5]))],
                [],
                colorTable: null);

            writer.AddSound(soundKey.CanonicalId, MakeSound([7, 7]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack], NullDecoder.Instance);

        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(spriteKey))), Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(soundKey))), Is.EqualTo(new byte[] { 7, 7 }));
        Assert.That(source.TryGetStream(animationKey), Is.Null);
    }

    [Test]
    public void SoundStreamTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSound("battle-unit-attack/x/0", MakeSound([1, 2, 3, 4]));
            writer.AddSound("battle-unit-attack/x/1", MakeSound([5, 6]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetStream sound = pack.OpenSound(pack.Manifest.Sounds[0]);

        using Stream data = sound.Open();
        byte[] buffer = new byte[8];

        Assert.That(data.Length, Is.EqualTo(4));
        Assert.That(data.Read(buffer), Is.EqualTo(4));
        Assert.That(buffer, Is.EqualTo(new byte[] { 1, 2, 3, 4, 0, 0, 0, 0 }));
        Assert.That(data.Read(buffer), Is.Zero);
        Assert.That(data.Position, Is.EqualTo(4));

        data.Seek(-3, SeekOrigin.End);

        Assert.That(data.Position, Is.EqualTo(1));
        Assert.That(() => data.Seek(5, SeekOrigin.Begin), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(ReadAll(sound), Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
        Assert.That(ReadAll(pack.OpenSound(pack.Manifest.Sounds[1])), Is.EqualTo(new byte[] { 5, 6 }));
    }

    [Test]
    public void NoStagingFilesTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("done.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite("unit-face/x", MakeFrame(new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [1, 2, 3])), [], colorTable: null);

            Assert.That(sb.GetTree(), Is.EquivalentTo(["done.galleanpack.tmp"]));

            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("abandoned.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite("unit-face/x", MakeFrame(new AssetSpriteMetadata(4, 4, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(4, 4, [1, 2, 3])), [], colorTable: null);
        }

        Assert.That(sb.GetTree(), Is.EquivalentTo(["done.galleanpack"]));
    }

    [Test]
    public void InvalidManifestRangeTest()
    {
        using Sandbox sb = Sandbox.Create();

        Assert.That(() => AssetPack.Read(WritePack(sb, "negative-length.galleanpack", 32, -1)), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => AssetPack.Read(WritePack(sb, "truncated.galleanpack", 32, 64)), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => AssetPack.Read(WritePack(sb, "huge-length.galleanpack", 32, long.MaxValue)), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => AssetPack.Read(WritePack(sb, "overlapping.galleanpack", 0, 0)), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => AssetPack.Read(WritePack(sb, "negative-offset.galleanpack", -1, 0)), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => AssetPack.Read(WritePack(sb, "past-end.galleanpack", 1024, 0)), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => AssetPack.Read(WritePack(sb, "huge-offset.galleanpack", long.MaxValue, 0)), Throws.InstanceOf<InvalidDataException>());

        static string WritePack(Sandbox sb, string name, long manifestOffset, long manifestLength)
        {
            byte[] header = new byte[32];
            "GALLEANPACK"u8.CopyTo(header);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(12), AssetPack.CurrentFormat);
            BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(16), manifestOffset);
            BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(24), manifestLength);

            string path = sb.GetPath(name);
            File.WriteAllBytes(path, header);

            return path;
        }
    }

    [Test]
    public void InvalidDataTest()
    {
        using Sandbox sb = Sandbox.Create();

        string path = sb.GetPath("foreign.bin");
        File.WriteAllBytes(path, [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);

        Assert.That(() => AssetPack.Read(path), Throws.InstanceOf<InvalidDataException>());
    }

    [Test]
    public void UnsupportedVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] header = new byte[32];
        "GALLEANPACK"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(12), AssetPack.CurrentFormat - 1);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(16), 32);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(24), 0);

        string path = sb.GetPath("old.galleanpack");
        File.WriteAllBytes(path, header);

        Assert.Throws<AssetPackUnsupportedFormatException>(() => AssetPack.Read(path));
    }

    [Test]
    public void ManifestMaxSizeTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] header = new byte[32];
        "GALLEANPACK"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(12), AssetPack.CurrentFormat);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(16), 32);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(24), 268435457);

        string path = sb.GetPath("oversized.galleanpack");

        using (FileStream stream = File.Create(path))
        {
            stream.Write(header);
            stream.SetLength(268435489);
        }

        Assert.That(() => AssetPack.Read(path), Throws.InstanceOf<InvalidDataException>());
    }

    [Test]
    public void OverlayTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteKey replacedKey = new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = null };
        AssetSpriteKey keptKey = new AssetSpriteKey.Ground(WorldMapTerrain.Elf) { ModId = null };
        AssetAnimationKey addedKey = new AssetAnimationKey.Water { ModId = null };
        AssetSoundKey soundKey = new AssetSoundKey.BattleUnitAttack(new UnitDefinitionId("g000uu0001"), Variant: 0) { ModId = null };
        AssetSpriteMetadata metadata = new(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("base.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                replacedKey.CanonicalId,
                new AssetPack.Writer.EncodedFrame(metadata, MakeImage(10, 12, [1]), [
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(10, 12, [2]))
                ]),
                [],
                colorTable: null);

            writer.AddSprite(keptKey.CanonicalId, MakeFrame(metadata, MakeImage(10, 12, [3])), [], colorTable: null);
            writer.AddSound(soundKey.CanonicalId, MakeSound([7, 7]));

            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("overlay.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(replacedKey.CanonicalId, MakeFrame(metadata, MakeImage(20, 24, [4])), [], colorTable: null);

            writer.AddAnimation(
                addedKey.CanonicalId,
                new AssetAnimationMetadata(1, 10, 12, 0, 0, null, null),
                [MakeFrame(metadata, MakeImage(10, 12, [5]))],
                [],
                colorTable: null);

            writer.Complete();
        }

        using AssetPackSource<ReadOnlyMemory<byte>> source = new(
            [AssetPack.Read(sb.GetPath("base.galleanpack")), AssetPack.Read(sb.GetPath("overlay.galleanpack"))],
            NullDecoder.Instance);

        AssetSprite replaced = Assert.NotNull(source.TryGetSprite(replacedKey));
        AssetSprite kept = Assert.NotNull(source.TryGetSprite(keptKey));
        AssetAnimation added = Assert.NotNull(source.TryGetAnimation(addedKey));

        List<string> frames = [];

        foreach (AssetSprite frame in added.Frames)
        {
            frames.Add(FormatSprite(frame));
        }

        Assert.That(FormatSprite(replaced), Is.EqualTo("10x12 px 20x24 @0,0 - [4]"));
        Assert.That(source.TryGetSpriteLayer(replacedKey, AssetSpriteLayerType.Normal), Is.Null);
        Assert.That(FormatSprite(kept), Is.EqualTo("10x12 px 10x12 @0,0 - [3]"));
        Assert.That(frames, Is.EqualTo(["10x12 px 10x12 @0,0 - [5]"]));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(soundKey))), Is.EqualTo(new byte[] { 7, 7 }));
    }

    [Test]
    public void SparsePackTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("sparse.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                "ground/human/0/0",
                MakeFrame(new AssetSpriteMetadata(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(10, 12, [1])),
                [],
                colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("sparse.galleanpack"));

        Assert.That(pack.Manifest.Sparse, Is.True);
        Assert.That(FormatPack(pack), Is.EqualTo(["ground/human/0/0 sprite 10x12 px 10x12 @0,0 - [1]"]));
    }

    [Test]
    public void LocalizedSoundTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSound("briefing-voice/s108sc0000", MakeSound([1, 1]));
            writer.AddSound("briefing-voice/s108sc0000@de", MakeSound([2, 2]));
            writer.AddSound("menu-music", MakeSound([3, 3]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack], NullDecoder.Instance);

        AssetSoundKey voice = new AssetSoundKey.BriefingVoice(new ScenarioId("S108SC0000")) { ModId = null };
        AssetSoundKey music = new AssetSoundKey.MenuMusic { ModId = null };

        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(voice))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(voice with { Language = Language.German }))), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(voice with { Language = Language.Polish }))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(music with { Language = Language.German }))), Is.EqualTo(new byte[] { 3, 3 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetSound(voice with { Language = Language.German })).Data), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetSound(voice with { Language = Language.Polish })).Data), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(source.TryGetSoundMetadata(music with { Language = Language.German }), Is.EqualTo(new AssetSoundMetadata(null, null)));
        Assert.That(source.TryGetSoundMetadata(new AssetSoundKey.BriefingMusic { ModId = null, Language = Language.German }), Is.Null);
    }

    [Test]
    public void SharedFramesTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetAnimationKey key = new AssetAnimationKey.Water { ModId = null };
        AssetSpriteMetadata metadata = new(4, 4, PixelWidth: 0, PixelHeight: 0, 1, 2, Additive: false);
        AssetSpriteMetadata movedMetadata = new(4, 4, PixelWidth: 0, PixelHeight: 0, 3, 4, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation(
                key.CanonicalId,
                new AssetAnimationMetadata(4, 4, 4, 0, 0, null, null),
                [
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [1]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [5]))
                    ]),
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [2]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [6]))
                    ]),
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(4, 4, [1]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [5]))
                    ]),
                    new AssetPack.Writer.EncodedFrame(movedMetadata, MakeImage(4, 4, [1]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(2, 2, [5]))
                    ])
                ],
                [],
                colorTable: null);

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<int> source = new([pack], new CountingDecoder());

        AssetAnimation<int> animation = Assert.NotNull(source.TryGetAnimation(key));
        List<string> frameRows = [];

        foreach (AssetSprite<int> frame in animation.Frames)
        {
            frameRows.Add($"{FormatSpriteMetadata(frame.Metadata)} decode {frame.Pixels}");
        }

        Assert.That(frameRows, Is.EqualTo([
            "4x4 px 4x4 @1,2 - decode 0",
            "4x4 px 4x4 @1,2 - decode 1",
            "4x4 px 4x4 @1,2 - decode 0",
            "4x4 px 4x4 @3,4 - decode 2"
        ]));

        IReadOnlyList<AssetSpriteLayer<int>> layers = Assert.NotNull(source.TryGetAnimationLayer(key, AssetSpriteLayerType.Normal));
        List<string> layerRows = [];

        foreach (AssetSpriteLayer<int> layer in layers)
        {
            layerRows.Add($"px {layer.PixelWidth}x{layer.PixelHeight} decode {layer.Pixels}");
        }

        Assert.That(layerRows, Is.EqualTo([
            "px 2x2 decode 3",
            "px 2x2 decode 4",
            "px 2x2 decode 3",
            "px 2x2 decode 5"
        ]));
    }


    [Test]
    public void ModTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteKey replacedKey = new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = null };
        AssetSpriteKey keptKey = new AssetSpriteKey.Ground(WorldMapTerrain.Elf) { ModId = null };
        AssetAnimationKey addedKey = new AssetAnimationKey.Water { ModId = null };
        AssetSoundKey voice = new AssetSoundKey.BriefingVoice(new ScenarioId("S108SC0000")) { ModId = null };
        AssetSpriteKey modReplacedKey = new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = new ModId("renegades") };
        AssetSpriteKey modKeptKey = new AssetSpriteKey.Ground(WorldMapTerrain.Elf) { ModId = new ModId("renegades") };
        AssetAnimationKey modAddedKey = new AssetAnimationKey.Water { ModId = new ModId("renegades") };
        AssetSoundKey modVoice = new AssetSoundKey.BriefingVoice(new ScenarioId("S108SC0000")) { ModId = new ModId("renegades") };
        AssetSpriteMetadata metadata = new(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite("ground/human#renegades", MakeFrame(metadata, MakeImage(20, 24, [4])), [], colorTable: null);
            writer.AddSprite("ground/human#alliance", MakeFrame(metadata, MakeImage(30, 36, [6])), [], colorTable: null);
            writer.AddSprite("ground/human", MakeFrame(metadata, MakeImage(10, 12, [1])), [], colorTable: null);
            writer.AddSprite("ground/elf", MakeFrame(metadata, MakeImage(10, 12, [3])), [], colorTable: null);
            writer.AddAnimation(
                "water#renegades",
                new AssetAnimationMetadata(1, 10, 12, 0, 0, null, null),
                [MakeFrame(metadata, MakeImage(10, 12, [5]))],
                [],
                colorTable: null);
            writer.AddSound("briefing-voice/s108sc0000#renegades", MakeSound([8, 8]));
            writer.AddSound("briefing-voice/s108sc0000", MakeSound([1, 1]));
            writer.AddSound("briefing-voice/s108sc0000@de", MakeSound([2, 2]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack], NullDecoder.Instance);

        AssetSprite replaced = Assert.NotNull(source.TryGetSprite(replacedKey));
        AssetSprite kept = Assert.NotNull(source.TryGetSprite(keptKey));
        AssetSprite modReplaced = Assert.NotNull(source.TryGetSprite(modReplacedKey));
        AssetSprite modKept = Assert.NotNull(source.TryGetSprite(modKeptKey));

        Assert.That(FormatSprite(replaced), Is.EqualTo("10x12 px 10x12 @0,0 - [1]"));
        Assert.That(FormatSprite(kept), Is.EqualTo("10x12 px 10x12 @0,0 - [3]"));
        Assert.That(source.TryGetAnimationMetadata(addedKey), Is.Null);
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(voice))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(voice with { Language = Language.German }))), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(FormatSprite(modReplaced), Is.EqualTo("10x12 px 20x24 @0,0 - [4]"));
        Assert.That(FormatSprite(modKept), Is.EqualTo("10x12 px 10x12 @0,0 - [3]"));
        Assert.That(source.TryGetAnimationMetadata(modAddedKey), Is.EqualTo(new AssetAnimationMetadata(1, 10, 12, 0, 0, null, null)));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(modVoice))), Is.EqualTo(new byte[] { 8, 8 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(modVoice with { Language = Language.German }))), Is.EqualTo(new byte[] { 8, 8 }));
    }

    [Test]
    public void LocalizedModSoundTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSoundKey campaignVoice = new AssetSoundKey.VictoryVoice(new ScenarioId("S107SC0000")) { ModId = null };
        AssetSoundKey sharedVoice = new AssetSoundKey.VictoryVoice(new ScenarioId("S107SC0000")) { ModId = new ModId("mns") };
        AssetSoundKey modVoice = new AssetSoundKey.VictoryVoice(new ScenarioId("S263SC0000")) { ModId = new ModId("dzieje-nevendaar") };

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSound("victory-voice/s107sc0000@ru", MakeSound([1, 1]));
            writer.AddSound("victory-voice/s107sc0000@en", MakeSound([2, 2]));
            writer.AddSound("victory-voice/s263sc0000#dzieje-nevendaar@ru", MakeSound([3, 3]));
            writer.AddSound("victory-voice/s263sc0000#dzieje-nevendaar@pl", MakeSound([4, 4]));

            writer.Complete();
        }

        using AssetPackSource<ReadOnlyMemory<byte>> source = new([AssetPack.Read(sb.GetPath("test.galleanpack"))], NullDecoder.Instance);

        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(campaignVoice with { Language = Language.Russian }))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(sharedVoice with { Language = Language.Russian }))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(sharedVoice with { Language = Language.English }))), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(source.TryGetStream(sharedVoice with { Language = Language.German }), Is.Null);
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(modVoice with { Language = Language.Russian }))), Is.EqualTo(new byte[] { 3, 3 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(modVoice with { Language = Language.Polish }))), Is.EqualTo(new byte[] { 4, 4 }));
        Assert.That(source.TryGetStream(modVoice with { Language = Language.English }), Is.Null);
    }

    [Test]
    public void DerivedRoundTripTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteMetadata metadata = new(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite("unit-face/g000uu7561#mns", MakeFrame(metadata, MakeImage(10, 12, [1])), [], colorTable: null);
            writer.AddDerivedSprite("unit-face/g000uu7562#mns", "unit-face/g000uu0007", colorTable: null);
            writer.AddDerivedSprite("unit-face/g000uu7563#mns", "unit-face/g000uu0007", MakeColorTable(2, [2, 3]));
            writer.AddDerivedAnimation("battle-unit/g000uu7562/idle/attacker#mns", "battle-unit/g000uu0007/idle/attacker", colorTable: null);
            writer.AddDerivedAnimation("battle-unit/g000uu7563/idle/attacker#mns", "battle-unit/g000uu0007/idle/attacker", MakeColorTable(3, [4, 5, 6]));
            writer.AddSound("briefing-voice/s108sc0000#mns", MakeSound([7]));
            writer.AddDerivedSound("briefing-voice/s109sc0000#mns", "briefing-voice/s108sc0000");

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("test.galleanpack"));

        Assert.That(FormatDerived(pack), Is.EqualTo([
            "sprite unit-face/g000uu7561#mns base ",
            "sprite unit-face/g000uu7562#mns base unit-face/g000uu0007",
            "sprite unit-face/g000uu7563#mns base unit-face/g000uu0007 color table 2 [2,3]",
            "animation battle-unit/g000uu7562/idle/attacker#mns base battle-unit/g000uu0007/idle/attacker",
            "animation battle-unit/g000uu7563/idle/attacker#mns base battle-unit/g000uu0007/idle/attacker color table 3 [4,5,6]",
            "sound briefing-voice/s108sc0000#mns base ",
            "sound briefing-voice/s109sc0000#mns base briefing-voice/s108sc0000"
        ]));
    }

    [Test]
    public void DerivedTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetAnimationKey baseKey = new AssetAnimationKey.BattleUnit(new UnitDefinitionId("g000uu0007"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = null };
        AssetAnimationKey copyKey = new AssetAnimationKey.BattleUnit(new UnitDefinitionId("g000uu7561"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = new ModId("mns") };
        AssetAnimationKey recolorKey = new AssetAnimationKey.BattleUnit(new UnitDefinitionId("g000uu7562"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = new ModId("mns") };
        AssetAnimationKey sameIdKey = new AssetAnimationKey.BattleUnit(new UnitDefinitionId("g000uu0007"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = new ModId("mns") };
        AssetAnimationKey danglingKey = new AssetAnimationKey.BattleUnit(new UnitDefinitionId("g000uu7563"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = new ModId("mns") };
        AssetAnimationKey chainedKey = new AssetAnimationKey.BattleUnit(new UnitDefinitionId("g000uu7564"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = new ModId("mns") };
        AssetSpriteKey faceKey = new AssetSpriteKey.UnitFace(new UnitDefinitionId("g000uu7562")) { ModId = new ModId("mns") };
        AssetSpriteMetadata metadata = new(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("base.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation(
                "battle-unit/g000uu0007/idle/attacker",
                new AssetAnimationMetadata(1, 10, 12, 3, 4, null, null),
                [
                    new AssetPack.Writer.EncodedFrame(metadata, MakeImage(10, 12, [1]), [
                        new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(10, 12, [2]))
                    ])
                ],
                [],
                colorTable: null);

            writer.AddSprite(
                "unit-face/g000uu0007",
                new AssetPack.Writer.EncodedFrame(metadata, MakeImage(10, 12, [3]), [
                    new AssetPack.Writer.EncodedSpriteLayer(AssetSpriteLayerType.Normal, MakeImage(10, 12, [4]))
                ]),
                [],
                colorTable: null);

            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("mod.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddDerivedAnimation("battle-unit/g000uu7561/idle/attacker#mns", "battle-unit/g000uu0007/idle/attacker", colorTable: null);
            writer.AddDerivedAnimation("battle-unit/g000uu7562/idle/attacker#mns", "battle-unit/g000uu0007/idle/attacker", MakeColorTable(2, [5]));
            writer.AddDerivedAnimation("battle-unit/g000uu0007/idle/attacker#mns", "battle-unit/g000uu0007/idle/attacker", MakeColorTable(2, [6]));
            writer.AddDerivedAnimation("battle-unit/g000uu7563/idle/attacker#mns", "battle-unit/g000uu9999/idle/attacker", MakeColorTable(2, [7]));
            writer.AddDerivedAnimation("battle-unit/g000uu7564/idle/attacker#mns", "battle-unit/g000uu7561/idle/attacker#mns", colorTable: null);
            writer.AddDerivedSprite("unit-face/g000uu7562#mns", "unit-face/g000uu0007", MakeColorTable(3, [8]));

            writer.Complete();
        }

        using AssetPackSource<ReadOnlyMemory<byte>> source = new(
            [AssetPack.Read(sb.GetPath("base.galleanpack")), AssetPack.Read(sb.GetPath("mod.galleanpack"))],
            NullDecoder.Instance);

        AssetAnimation copy = Assert.NotNull(source.TryGetAnimation(copyKey));
        AssetAnimation recolor = Assert.NotNull(source.TryGetAnimation(recolorKey));
        AssetAnimation sameId = Assert.NotNull(source.TryGetAnimation(sameIdKey));
        AssetSprite frame = Assert.NotNull(source.TryGetAnimationFrame(recolorKey, 0));
        IReadOnlyList<AssetSpriteLayer> layers = Assert.NotNull(source.TryGetAnimationLayer(recolorKey, AssetSpriteLayerType.Normal));
        AssetColorTable recolorTable = Assert.NotNull(source.TryGetAnimationColorTable(recolorKey));
        AssetColorTable sameIdTable = Assert.NotNull(source.TryGetAnimationColorTable(sameIdKey));
        AssetSprite face = Assert.NotNull(source.TryGetSprite(faceKey));
        AssetSpriteLayer faceLayer = Assert.NotNull(source.TryGetSpriteLayer(faceKey, AssetSpriteLayerType.Normal));
        AssetColorTable faceTable = Assert.NotNull(source.TryGetSpriteColorTable(faceKey));

        Assert.That(FormatSprite(copy.Frames[0]), Is.EqualTo("10x12 px 10x12 @0,0 - [1]"));
        Assert.That(source.TryGetAnimationColorTable(copyKey), Is.Null);
        Assert.That(FormatSprite(recolor.Frames[0]), Is.EqualTo("10x12 px 10x12 @0,0 - [1]"));
        Assert.That(FormatSprite(frame), Is.EqualTo("10x12 px 10x12 @0,0 - [1]"));
        Assert.That(source.TryGetAnimationMetadata(recolorKey), Is.EqualTo(new AssetAnimationMetadata(1, 10, 12, 3, 4, null, null)));
        Assert.That(FormatSpriteLayer(layers[0]), Is.EqualTo("px 10x12 [2]"));
        Assert.That(FormatColorTable(recolorTable), Is.EqualTo("2 [5]"));
        Assert.That(FormatSprite(sameId.Frames[0]), Is.EqualTo("10x12 px 10x12 @0,0 - [1]"));
        Assert.That(FormatColorTable(sameIdTable), Is.EqualTo("2 [6]"));
        Assert.That(source.TryGetAnimationColorTable(baseKey), Is.Null);
        Assert.That(source.TryGetAnimation(danglingKey), Is.Null);
        Assert.That(source.TryGetAnimationMetadata(danglingKey), Is.Null);
        Assert.That(source.TryGetAnimation(chainedKey), Is.Null);
        Assert.That(FormatSprite(face), Is.EqualTo("10x12 px 10x12 @0,0 - [3]"));
        Assert.That(source.TryGetSpriteMetadata(faceKey), Is.EqualTo(new AssetSpriteMetadata(10, 12, 10, 12, 0, 0, Additive: false)));
        Assert.That(FormatSpriteLayer(faceLayer), Is.EqualTo("px 10x12 [4]"));
        Assert.That(FormatColorTable(faceTable), Is.EqualTo("3 [8]"));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(faceKey))), Is.EqualTo(new byte[] { 3 }));
    }

    [Test]
    public void DerivedSoundTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSoundKey copyVoice = new AssetSoundKey.BriefingVoice(new ScenarioId("S109SC0000")) { ModId = new ModId("mns") };
        AssetSoundKey packedVoice = new AssetSoundKey.BriefingVoice(new ScenarioId("S110SC0000")) { ModId = new ModId("mns") };
        AssetSoundKey danglingVoice = new AssetSoundKey.BriefingVoice(new ScenarioId("S111SC0000")) { ModId = new ModId("mns") };
        AssetSoundKey chainedVoice = new AssetSoundKey.BriefingVoice(new ScenarioId("S112SC0000")) { ModId = new ModId("mns") };
        AssetSoundKey music = new AssetSoundKey.BattleMusic(1) { ModId = new ModId("mns") };
        AssetSoundKey attack = new AssetSoundKey.BattleUnitAttack(new UnitDefinitionId("g000uu7562"), 0) { ModId = new ModId("mns") };

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("base.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSound("briefing-voice/s108sc0000", MakeSound([1, 1]));
            writer.AddSound("briefing-voice/s108sc0000@de", MakeSound([2, 2]));
            writer.AddSound("menu-music", MakeSound([3, 3]));
            writer.AddSound(
                "battle-unit-attack/g000uu0007/0",
                new AssetSound(new AssetSoundMetadata(AnimationFrame: 3, StartTime: TimeSpan.FromMilliseconds(20.0)), AssetStream.FromBytes(new byte[] { 4, 4 })));

            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("mod.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddDerivedSound("briefing-voice/s109sc0000#mns", "briefing-voice/s108sc0000");
            writer.AddDerivedSound("briefing-voice/s110sc0000#mns", "briefing-voice/s108sc0000");
            writer.AddSound("briefing-voice/s110sc0000#mns@de", MakeSound([5, 5]));
            writer.AddDerivedSound("briefing-voice/s111sc0000#mns", "briefing-voice/s999sc0000");
            writer.AddDerivedSound("briefing-voice/s112sc0000#mns", "briefing-voice/s109sc0000#mns");
            writer.AddDerivedSound("battle-music/1#mns", "menu-music");
            writer.AddDerivedSound("battle-unit-attack/g000uu7562/0#mns", "battle-unit-attack/g000uu0007/0");

            writer.Complete();
        }

        using AssetPackSource<ReadOnlyMemory<byte>> source = new(
            [AssetPack.Read(sb.GetPath("base.galleanpack")), AssetPack.Read(sb.GetPath("mod.galleanpack"))],
            NullDecoder.Instance);

        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(copyVoice))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(copyVoice with { Language = Language.German }))), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(copyVoice with { Language = Language.Polish }))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetSound(copyVoice with { Language = Language.German })).Data), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(packedVoice))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(packedVoice with { Language = Language.German }))), Is.EqualTo(new byte[] { 5, 5 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetStream(packedVoice with { Language = Language.Polish }))), Is.EqualTo(new byte[] { 1, 1 }));
        Assert.That(source.TryGetSound(danglingVoice), Is.Null);
        Assert.That(source.TryGetSoundMetadata(danglingVoice), Is.Null);
        Assert.That(source.TryGetStream(danglingVoice), Is.Null);
        Assert.That(source.TryGetSound(chainedVoice), Is.Null);
        Assert.That(ReadAll(Assert.NotNull(source.TryGetSound(music with { Language = Language.German })).Data), Is.EqualTo(new byte[] { 3, 3 }));
        Assert.That(ReadAll(Assert.NotNull(source.TryGetSound(attack)).Data), Is.EqualTo(new byte[] { 4, 4 }));
        Assert.That(source.TryGetSoundMetadata(attack), Is.EqualTo(new AssetSoundMetadata(AnimationFrame: 3, StartTime: TimeSpan.FromMilliseconds(20.0))));
    }

    [Test]
    public void IconTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetIconKey leadership = new AssetIconKey.Modifier(new UnitModifierDefinitionId("G000UM4006")) { ModId = null };
        AssetIconKey vampirism = new AssetIconKey.Modifier(new UnitModifierDefinitionId("G040UM0237")) { ModId = null };
        AssetIconKey fire = new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null };
        AssetIconKey magic = new AssetIconKey.AttackSource(new UnitAttackSource(8)) { ModId = null };
        AssetIconKey sound = new AssetIconKey.AttackSource(new UnitAttackSource(10)) { ModId = null };

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddIcon("modifier-icon/g000um4006", new AssetIcon(24.0, [new AssetIconPath("M2 2H22V22Z", AssetIconFillRule.NonZero, "#c0a040")]));
            writer.AddIcon("modifier-icon/g000um4006#mns", new AssetIcon(100.0, [new AssetIconPath("M5 5H95V95Z", AssetIconFillRule.NonZero, "#802020")]));
            writer.AddIcon(
                "modifier-icon/g040um0237#mns",
                new AssetIcon(
                    38.4,
                    [
                        new AssetIconPath("M0 0H8V8Z", AssetIconFillRule.EvenOdd, "#6a5a7a"),
                        new AssetIconPath("M1 1h2v2z", AssetIconFillRule.NonZero, "#1e140e")
                    ]));
            writer.AddIcon("attack-source-icon/4", new AssetIcon(24.0, [new AssetIconPath("M3 3H21V21Z", AssetIconFillRule.NonZero, "#c04010")]));
            writer.AddIcon("attack-source-icon/4#mns", new AssetIcon(100.0, [new AssetIconPath("M7 7H93V93Z", AssetIconFillRule.NonZero, "#a02000")]));
            writer.AddIcon("attack-source-icon/8#mns", new AssetIcon(48.0, [new AssetIconPath("M4 4H44V44Z", AssetIconFillRule.EvenOdd, "#5040a0")]));
            writer.AddIcon("attack-source-icon/10", new AssetIcon(24.0, [new AssetIconPath("M6 6H18V18Z", AssetIconFillRule.NonZero, null)]));

            writer.Complete();
        }

        using AssetPackSource<ReadOnlyMemory<byte>> source = new([AssetPack.Read(sb.GetPath("test.galleanpack"))], NullDecoder.Instance);

        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(leadership))), Is.EqualTo("24 - [#c0a040 NonZero M2 2H22V22Z]"));
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(leadership with { ModId = new ModId("mns") }))), Is.EqualTo("100 - [#802020 NonZero M5 5H95V95Z]"));
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(leadership with { ModId = new ModId("renegades") }))), Is.EqualTo("24 - [#c0a040 NonZero M2 2H22V22Z]"));
        Assert.That(source.TryGetIcon(vampirism), Is.Null);
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(vampirism with { ModId = new ModId("mns") }))), Is.EqualTo("38.4 - [#6a5a7a EvenOdd M0 0H8V8Z, #1e140e NonZero M1 1h2v2z]"));
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(fire))), Is.EqualTo("24 - [#c04010 NonZero M3 3H21V21Z]"));
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(fire with { ModId = new ModId("mns") }))), Is.EqualTo("100 - [#a02000 NonZero M7 7H93V93Z]"));
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(fire with { ModId = new ModId("renegades") }))), Is.EqualTo("24 - [#c04010 NonZero M3 3H21V21Z]"));
        Assert.That(source.TryGetIcon(magic), Is.Null);
        Assert.That(FormatIcon(Assert.NotNull(source.TryGetIcon(magic with { ModId = new ModId("mns") }))), Is.EqualTo("48 - [#5040a0 EvenOdd M4 4H44V44Z]"));
        Assert.That(source.TryGetIcon(magic with { ModId = new ModId("renegades") }), Is.Null);
        Assert.That(Assert.NotNull(source.TryGetIcon(sound)).Paths, Is.EqualTo([new AssetIconPath("M6 6H18V18Z", AssetIconFillRule.NonZero, null)]));
    }

    [Test]
    public void ManifestWithoutIconsTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] manifest = "{\"CreatedAt\":\"2026-01-02T03:04:05+00:00\",\"CreatedBy\":\"0.1.0+2d40300\",\"Sparse\":false,\"Sprites\":[],\"Animations\":[],\"Sounds\":[]}"u8.ToArray();
        byte[] header = new byte[32];
        "GALLEANPACK"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(12), AssetPack.CurrentFormat);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(16), 32);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(24), manifest.Length);

        string path = sb.GetPath("test.galleanpack");
        File.WriteAllBytes(path, [.. header, .. manifest]);

        using AssetPack pack = AssetPack.Read(path);

        Assert.That(pack.Manifest.Icons, Is.Empty);
    }

    [Test]
    public void ModIdsTest()
    {
        using Sandbox sb = Sandbox.Create();

        AssetSpriteMetadata metadata = new(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false);

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("base.galleanpack"), sparse: false, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite("ground/human", MakeFrame(metadata, MakeImage(10, 12, [1])), [], colorTable: null);
            writer.AddSprite("ground/human#alliance", MakeFrame(metadata, MakeImage(10, 12, [2])), [], colorTable: null);

            writer.Complete();
        }

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("overlay.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddAnimation(
                "water#renegades",
                new AssetAnimationMetadata(1, 10, 12, 0, 0, null, null),
                [MakeFrame(metadata, MakeImage(10, 12, [3]))],
                [],
                colorTable: null);
            writer.AddSound("briefing-voice/s108sc0000#clans@de", MakeSound([4]));

            writer.Complete();
        }

        using AssetPack pack = AssetPack.Read(sb.GetPath("base.galleanpack"));
        using AssetPack overlayPack = AssetPack.Read(sb.GetPath("overlay.galleanpack"));
        AssetPackSource<ReadOnlyMemory<byte>> source = new([pack, overlayPack], NullDecoder.Instance);

        Assert.That(source.ModIds, Is.EquivalentTo([new ModId("alliance"), new ModId("renegades"), new ModId("clans")]));
    }

    [Test]
    public void ReadStreamTest()
    {
        using Sandbox sb = Sandbox.Create();

        using (AssetPack.Writer writer = AssetPack.Writer.Create(sb.GetPath("test.galleanpack"), sparse: true, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300"))
        {
            writer.AddSprite(
                "ground/human",
                MakeFrame(new AssetSpriteMetadata(10, 12, PixelWidth: 0, PixelHeight: 0, 0, 0, Additive: false), MakeImage(10, 12, [1, 2, 3])),
                [],
                colorTable: null);
            writer.AddSound("battle-unit-attack/x/0", MakeSound([4, 5]));

            writer.Complete();
        }

        byte[] bytes = File.ReadAllBytes(sb.GetPath("test.galleanpack"));

        using AssetPack pack = AssetPack.Read(new MemoryStream(bytes));

        Assert.That(pack.Manifest.Sparse, Is.True);
        Assert.That(FormatPack(pack), Is.EqualTo([
            "ground/human sprite 10x12 px 10x12 @0,0 - [1,2,3]",
            "battle-unit-attack/x/0 sound [4,5]"
        ]));
    }
}
