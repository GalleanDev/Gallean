using Avalonia.Media;

namespace Gallean.Client;

internal sealed record BuildingBranchViewModel(BuildingBranchType Type)
{
    public Color Color => Type switch
    {
        BuildingBranchType.Fighter => Theme.BuildingGraph.FighterColor,
        BuildingBranchType.Ranger => Theme.BuildingGraph.RangerColor,
        BuildingBranchType.Mage => Theme.BuildingGraph.MageColor,
        BuildingBranchType.Special => Theme.BuildingGraph.SpecialColor,
        BuildingBranchType.Custom => Theme.BuildingGraph.CommonColor
    };
}
