using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Gallean.Client;

internal sealed class AudioPlayer : IAudioPlayer
{
    private const float MusicMixLevel = 0.8f;

    private static readonly TimeSpan MusicFadeDuration = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan VoiceFadeDuration = TimeSpan.FromMilliseconds(150);

    private readonly IAssetProvider assets;
    private readonly ILog log;
    private readonly SoundDecoder.Pool ambientPool;
    private readonly MixingSampleProvider sounds = CreateMixer();
    private readonly MixingSampleProvider music = CreateMixer();
    private readonly CubicVolumeSampleProvider soundsVolume;
    private readonly CubicVolumeSampleProvider musicVolume;
    private readonly AudioOutput output;

    public AudioPlayer(IAssetProvider assets, AudioOutput output, ILog log, float initialSoundVolume, float initialMusicVolume)
    {
        this.assets = assets;
        this.output = output;
        this.log = log;

        ambientPool = new SoundDecoder.Pool(assets, 64);
        soundsVolume = new CubicVolumeSampleProvider(sounds, initialSoundVolume);
        musicVolume = new CubicVolumeSampleProvider(new VolumeSampleProvider(music) { Volume = MusicMixLevel }, initialMusicVolume);

        output.AddInput(soundsVolume);
        output.AddInput(musicVolume);
    }

    public float SoundVolume
    {
        get => soundsVolume.Volume;
        set => soundsVolume.Volume = value;
    }

    public float MusicVolume
    {
        get => musicVolume.Volume;
        set => musicVolume.Volume = value;
    }

    public IAudioPlayback? PlaySound(AssetSoundKey key)
    {
        if (!output.IsOpen)
        {
            return null;
        }

        using AssetCache<Sound>.Lease? lease = assets.GetOptionalSound(key);

        if (lease is null)
        {
            return null;
        }

        Sound sound = lease;
        SoundSampleProvider samples = SoundSampleProvider.Single(sound, sounds.WaveFormat);

        if (TryAddMixerInput(sounds, samples))
        {
            return samples;
        }
        else
        {
            return null;
        }
    }

    public IMusicPlayback? PlayMusic(MusicQueue queue, MusicPosition position)
    {
        if (!output.IsOpen)
        {
            return null;
        }

        MusicSampleProvider samples = new(new MusicQueueSampleProvider(assets, queue, position), MusicFadeDuration);

        if (TryAddMixerInput(music, samples))
        {
            return samples;
        }
        else
        {
            return null;
        }
    }

    public IAudioPlayback? PlayVoice(AssetSoundKey key)
    {
        if (!output.IsOpen)
        {
            return null;
        }

        MusicQueueSampleProvider voice = new(assets, MusicQueue.Create([key], isLooping: false), MusicPosition.Start);
        MusicSampleProvider samples = new(voice, VoiceFadeDuration);

        if (TryAddMixerInput(music, samples))
        {
            return samples;
        }
        else
        {
            return null;
        }
    }

    public IAmbientAudioPlayback? PlayAmbientSound(AssetSoundKey key, float volume, float pan)
    {
        if (!output.IsOpen)
        {
            return null;
        }

        SoundLoopSampleProvider loop = new(ambientPool, key);
        AmbientSoundSampleProvider samples = new(loop, volume, pan);

        if (TryAddMixerInput(sounds, samples))
        {
            return samples;
        }
        else
        {
            return null;
        }
    }

    private static MixingSampleProvider CreateMixer()
    {
        return new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels))
        {
            ReadFully = true
        };
    }

    private bool TryAddMixerInput(MixingSampleProvider mixer, ISampleProvider input)
    {
        try
        {
            mixer.AddMixerInput(input);

            return true;
        }
        catch (Exception ex)
        {
            log.Error("Failed to add sound to the output.", ex);

            return false;
        }
    }
}
