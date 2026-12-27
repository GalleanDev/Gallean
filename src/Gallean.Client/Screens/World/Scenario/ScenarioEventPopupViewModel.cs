using System.Collections.Immutable;
using System.Collections.ObjectModel;

namespace Gallean.Client;

internal sealed class ScenarioEventPopupViewModel : AbstractLiveBackgroundScreenViewModel
{
    private readonly ImmutableArray<ScenarioEventPopupMessage> messages;
    private readonly ModId? modId;
    private readonly bool voiceOver;
    private AssetSoundKey? voice;

    public ScenarioEventPopupViewModel(ImmutableArray<ScenarioEventPopupMessage> messages, ModId? modId, bool voiceOver)
    {
        this.messages = messages;
        this.modId = modId;
        this.voiceOver = voiceOver;

        Reveal(messages[0]);
    }

    public ObservableCollection<ScenarioEventPopupMessageViewModel> Messages { get; } = [];
    public ScenarioEventPopupPortraitViewModel LeftPortrait { get; } = new();
    public ScenarioEventPopupPortraitViewModel RightPortrait { get; } = new();

    public override TimeSpan RevealDuration => TimeSpan.FromMilliseconds(250);
    public override AssetSoundKey OpenSound => new AssetSoundKey.InterfaceOpen { ModId = modId };
    public override AssetSoundKey? Voice => voiceOver ? voice : null;
    public override bool CanContinue => true;

    protected override bool TryClose()
    {
        if (Messages.Count < messages.Length)
        {
            Reveal(messages[Messages.Count]);

            return false;
        }
        else
        {
            CloseSelf();

            return true;
        }
    }

    private void Reveal(ScenarioEventPopupMessage message)
    {
        Messages.Add(new ScenarioEventPopupMessageViewModel(message));
        voice = message.Voice;
        OnPropertyChanged(nameof(Voice));

        if (message.PortraitKey is { } portraitKey)
        {
            ScenarioEventPopupPortraitViewModel portraitViewModel = message.IsPortraitLeft ? LeftPortrait : RightPortrait;
            portraitViewModel.PortraitKey = portraitKey;

            LeftPortrait.IsActive = message.IsPortraitLeft;
            RightPortrait.IsActive = !message.IsPortraitLeft;
        }
        else
        {
            LeftPortrait.IsActive = false;
            RightPortrait.IsActive = false;
        }
    }
}
