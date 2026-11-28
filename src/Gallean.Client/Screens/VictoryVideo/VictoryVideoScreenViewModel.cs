using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class VictoryVideoScreenViewModel(
    AssetAnimationKey video,
    AssetSoundKey? voice,
    IAudioPlayer audioPlayer,
    GameEndedScreenViewModel gameEnded) : AbstractScreenViewModel
{
    private IAudioPlayback? voicePlayback;

    public AssetAnimationKey Video { get; } = video;
    public bool HasVoice { get; } = voice is not null;
    public override ScreenMusic Music => HasVoice ? ScreenMusic.None : gameEnded.Music;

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
        Continue();

        return true;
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
}
