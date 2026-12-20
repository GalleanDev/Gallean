using System.Runtime.ExceptionServices;
using Avalonia.Threading;
using NAudio.Wave;
using NAudio.Wave.Alsa;
using NAudio.Wave.SampleProviders;

namespace Gallean.Client;

internal sealed class AudioOutput : IDisposable
{
    private readonly ILog log;
    private readonly MixingSampleProvider mixer = CreateMixer();
    private IWavePlayer? device;

    private AudioOutput(ILog log)
    {
        this.log = log;
    }

    public bool IsOpen => device is not null;

    public static async Task<AudioOutput> CreateAsync(ILog log)
    {
        AudioOutput output = new(log);
        await output.StartAsync();

        return output;
    }

    public void AddInput(ISampleProvider input)
    {
        mixer.AddMixerInput(input);
    }

    public void Dispose()
    {
        device?.Dispose();
    }

    private static MixingSampleProvider CreateMixer()
    {
        WaveFormat waveFormat = WaveFormat.CreateIeeeFloatWaveFormat(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels);

        return new MixingSampleProvider(waveFormat)
        {
            ReadFully = true
        };
    }

    private static async Task<IWavePlayer> CreateDeviceAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            WasapiPlayerBuilder builder = new();

            return await builder.WithDefaultDeviceStreamRouting().BuildAsync();
        }
        else if (OperatingSystem.IsLinux())
        {
            return new AlsaOut();
        }
        else if (OperatingSystem.IsMacOSVersionAtLeast(10, 5))
        {
            return await new AudioQueuePlayerBuilder().WithLatency(200).BuildAsync();
        }
        else
        {
            throw new PlatformNotSupportedException("No sound output is available on this platform.");
        }
    }

    private async Task StartAsync()
    {
        try
        {
            device = await CreateDeviceAsync();
            device.PlaybackStopped += OnPlaybackStopped;
            device.Init(mixer);
            device.Play();
        }
        catch (Exception ex)
        {
            device?.Dispose();
            device = null;

            log.Error("Failed to initialize sound output.", ex);
        }
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is not null)
        {
            Exception ex = e.Exception;

            Dispatcher.UIThread.Post(() =>
            {
                if (ex is SoundDecodeException decodeException)
                {
                    ExceptionDispatchInfo.Capture(decodeException).Throw();
                }
                else
                {
                    device?.Dispose();
                    device = null;

                    log.Error("Sound output failed.", ex);
                }
            });
        }
    }
}
