using Gallean.Engine;

namespace Gallean.Client;

internal sealed record ScenarioModViewModel(
    ModInfo? Mod,
    IGameTextProvider Texts,
    IGameDefinitionProvider Definitions,
    IUnitStatsProvider Stats)
{
    public string Name
    {
        get
        {
            if (Mod is not null)
            {
                return Mod.Name;
            }
            else
            {
                return Tr("Original game");
            }
        }
    }
}
