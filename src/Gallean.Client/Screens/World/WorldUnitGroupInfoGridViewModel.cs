using Gallean.Engine;

namespace Gallean.Client;

internal sealed record WorldUnitGroupInfoGridViewModel(
    IReadOnlyList<WorldUnitGroupInfoUnitViewModel> Units,
    bool IsFacingLeft,
    int ExperienceKilled)
{
    public static WorldUnitGroupInfoGridViewModel Empty { get; } = new([], IsFacingLeft: false, ExperienceKilled: 0);

    public static WorldUnitGroupInfoGridViewModel Create(
        UnitGrid<WorldUnit> grid,
        bool isFacingLeft,
        WorldPlayer? owner,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        List<WorldUnitGroupInfoUnitViewModel> units = [];
        int experienceKilled = 0;

        foreach ((WorldUnit unit, GridPosition position) in grid.GetUnits())
        {
            bool isLarge = grid.IsLargeAt(position);

            units.Add(WorldUnitGroupInfoUnitViewModel.Create(unit, position, isLarge, isFacingLeft, owner, definitions, texts, stats));

            if (unit.IsAlive)
            {
                UnitStats unitStats = stats.GetWorldUnitStats(unit);

                experienceKilled += unitStats.ExperienceKilled;
            }
        }

        return new WorldUnitGroupInfoGridViewModel(units, isFacingLeft, experienceKilled);
    }
}
