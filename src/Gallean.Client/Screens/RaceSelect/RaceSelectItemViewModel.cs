using CommunityToolkit.Mvvm.ComponentModel;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class RaceSelectItemViewModel : ObservableObject
{
    private readonly RaceSelectScreenViewModel screen;

    public RaceSelectItemViewModel(RaceSelectScreenViewModel screen, ScenarioRace scenarioRace, string name, PlayerType playerType)
    {
        this.screen = screen;

        ScenarioRace = scenarioRace;
        Name = name;
        PlayerType = playerType;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHuman))]
    public partial PlayerType PlayerType { get; set; }

    public ScenarioRace ScenarioRace { get; }
    public string Name { get; }

    public IReadOnlyList<PlayerType> PlayerTypes { get; } = Enum.GetValues<PlayerType>();
    public WorldRace Race => ScenarioRace.Race;
    public bool IsHuman => PlayerType == PlayerType.Human;

    public void CyclePlayerType(int step)
    {
        if (PlayerTypes.Count < 2)
        {
            return;
        }

        int index = 0;

        for (int i = 0; i < PlayerTypes.Count; i++)
        {
            if (PlayerTypes[i] == PlayerType)
            {
                index = i;
                break;
            }
        }

        PlayerType = PlayerTypes[(index + step).Mod(PlayerTypes.Count)];
    }

    partial void OnPlayerTypeChanged(PlayerType value)
    {
        screen.OnPlayerTypeChanged();
    }
}
