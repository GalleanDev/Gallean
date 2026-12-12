namespace Gallean.Client.Tests;

public sealed class SoundLoopSampleProviderTests
{
    [Test]
    public void LoopingTest()
    {
        AssetSoundKey key = new AssetSoundKey.Ambient(AssetSoundKey.AmbientSoundType.City) { ModId = null };
        TestAssetProviderBuilder builder = new();
        AssetSound sound = builder.CreateSound(TestSounds.Create(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels, 64));

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => throw new InvalidOperationException("No sprite expected."), long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animation expected."), long.MaxValue)
            .ResolveSound(_ => sound, long.MaxValue)
            .Build();
        SoundDecoder.Pool pool = new(assets, 1);
        using SoundLoopSampleProvider provider = new(pool, key);
        float[] samples = new float[384];

        int read = provider.Read(samples);

        Assert.That(read, Is.EqualTo(384));
        Assert.That(assets.OptionalAssets, Is.EqualTo([key]));
    }

    [Test]
    public void ReuseTest()
    {
        AssetSoundKey key = new AssetSoundKey.Ambient(AssetSoundKey.AmbientSoundType.City) { ModId = null };
        TestAssetProviderBuilder builder = new();
        AssetSound sound = builder.CreateSound(TestSounds.Create(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels, 64));

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => throw new InvalidOperationException("No sprite expected."), long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animation expected."), long.MaxValue)
            .ResolveSound(_ => sound, long.MaxValue)
            .Build();
        SoundDecoder.Pool pool = new(assets, 1);
        SoundLoopSampleProvider first = new(pool, key);
        using SoundLoopSampleProvider second = new(pool, key);
        float[] samples = new float[128];

        first.Read(samples);
        first.Dispose();
        int read = second.Read(samples);

        Assert.That(read, Is.EqualTo(128));
        Assert.That(assets.OptionalAssets, Is.EqualTo([key]));
    }

    [Test]
    public void SizeLimitTest()
    {
        AssetSoundKey key = new AssetSoundKey.Ambient(AssetSoundKey.AmbientSoundType.City) { ModId = null };
        TestAssetProviderBuilder builder = new();
        AssetSound sound = builder.CreateSound(TestSounds.Create(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels, 64));

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => throw new InvalidOperationException("No sprite expected."), long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animation expected."), long.MaxValue)
            .ResolveSound(_ => sound, long.MaxValue)
            .Build();
        SoundDecoder.Pool pool = new(assets, 0);
        SoundLoopSampleProvider first = new(pool, key);
        using SoundLoopSampleProvider second = new(pool, key);
        float[] samples = new float[128];

        first.Read(samples);
        first.Dispose();
        int read = second.Read(samples);

        Assert.That(read, Is.EqualTo(128));
        Assert.That(assets.OptionalAssets, Is.EqualTo([key, key]));
    }
}
