using NAudio.Wave;

namespace Gallean.Client;

internal sealed class VoiceOverSampleProvider(
    ISampleProvider music,
    ISampleProvider voices,
    float musicMixLevel,
    TimeSpan fadeDownDuration,
    TimeSpan fadeUpDuration) : ISampleProvider
{
    private readonly float fadeDownRatio = GetGainRatio(musicMixLevel, music, fadeDownDuration);
    private readonly float fadeUpRatio = GetGainRatio(1.0f / musicMixLevel, music, fadeUpDuration);
    private float[] voiceBuffer = [];
    private float musicGain = 1;

    public WaveFormat WaveFormat => music.WaveFormat;

    public int Read(Span<float> buffer)
    {
        if (voiceBuffer.Length < buffer.Length)
        {
            voiceBuffer = new float[buffer.Length];
        }

        Span<float> voiceSamples = voiceBuffer.AsSpan(0, buffer.Length);
        int voiceSampleCount = voices.Read(voiceSamples);
        voiceSamples[voiceSampleCount..].Clear();

        int musicSampleCount = music.Read(buffer);
        buffer[musicSampleCount..].Clear();

        int count = Math.Max(musicSampleCount, voiceSampleCount);

        for (int index = 0; index < count; index += SoundDecoder.MixerChannels)
        {
            if (index < voiceSampleCount)
            {
                musicGain = Math.Max(musicGain * fadeDownRatio, musicMixLevel);
            }
            else
            {
                musicGain = Math.Min(musicGain * fadeUpRatio, 1);
            }

            buffer[index] = (buffer[index] * musicGain) + voiceSamples[index];
            buffer[index + 1] = (buffer[index + 1] * musicGain) + voiceSamples[index + 1];
        }

        return count;
    }

    private static float GetGainRatio(float gain, ISampleProvider music, TimeSpan duration)
    {
        double frameCount = music.WaveFormat.SampleRate * duration.TotalSeconds;

        return (float)Math.Pow(gain, 1.0 / frameCount);
    }
}
