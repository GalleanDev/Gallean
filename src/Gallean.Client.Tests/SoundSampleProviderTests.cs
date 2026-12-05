using NAudio.Wave;

namespace Gallean.Client.Tests;

public sealed class SoundSampleProviderTests
{
    [Test]
    public void PlayToEndTest()
    {
        SoundSampleProvider provider = SoundSampleProvider.Single(
            new Sound([0.5f, 0.5f, 0.25f, 0.25f, 1.0f, 1.0f]),
            WaveFormat.CreateIeeeFloatWaveFormat(200, 2));
        float[] buffer = new float[4];

        Assert.That(provider.Read(buffer), Is.EqualTo(4));
        Assert.That(buffer, Is.EqualTo([0.5f, 0.5f, 0.25f, 0.25f]));

        Assert.That(provider.Read(buffer), Is.EqualTo(2));
        Assert.That(buffer[..2], Is.EqualTo([1.0f, 1.0f]));

        Assert.That(provider.Read(buffer), Is.EqualTo(0));
    }

    [Test]
    public void StopTest()
    {
        SoundSampleProvider provider = SoundSampleProvider.Single(
            new Sound([0.5f, 0.5f, 0.25f, 0.25f, 1.0f, 1.0f]),
            WaveFormat.CreateIeeeFloatWaveFormat(200, 2));
        float[] buffer = new float[4];

        Assert.That(provider.Read(buffer), Is.EqualTo(4));
        Assert.That(buffer, Is.EqualTo([0.5f, 0.5f, 0.25f, 0.25f]));

        provider.Stop();

        Assert.That(provider.Read(buffer), Is.EqualTo(0));
    }
}
