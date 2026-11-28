using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class VictoryVideoScreenViewModel(
    AssetAnimationKey video,
    AssetSoundKey? voice,
    IAudioPlayer audioPlayer,
    GameEndedScreenViewModel gameEnded) : AbstractScreenViewModel
{
    private static readonly TimeSpan SkipRequestDuration = TimeSpan.FromSeconds(3);

    private IAudioPlayback? voicePlayback;

    public AssetAnimationKey Video { get; } = video;
    public bool HasVoice { get; } = voice is not null;
    public override ScreenMusic Music => HasVoice ? ScreenMusic.None : gameEnded.Music;

    [ObservableProperty]
    public partial bool IsSkipRequested { get; private set; }

    public override void Dispose()
    {
        voicePlayback?.Stop();
    }

    protected override void OnOpened()
    {
        if (voice is not null)
        {
            voicePlayback = audioPlayer.PlayVoice(voice);
        }
    }

    protected override bool TryClose()
    {
        Skip();

        return true;
    }

    [RelayCommand]
    private void Skip()
    {
        if (IsSkipRequested)
        {
            Continue();
        }
        else
        {
            IsSkipRequested = true;
            ExpireSkipRequestAsync().FileAndForget();
        }
    }

    [RelayCommand]
    private void Continue()
    {
        if (!IsOpen)
        {
            return;
        }

        ReplaceSelf(gameEnded);
    }

    private async Task ExpireSkipRequestAsync()
    {
        await Task.Delay(SkipRequestDuration);

        IsSkipRequested = false;
    }
}
