namespace Gallean.Engine;

public closed record UnitWorldModifierCondition
{
    public sealed record Lord(LordCategory Category) : UnitWorldModifierCondition;

    public sealed record Terrain(WorldMapTerrain Value) : UnitWorldModifierCondition;

    public sealed record Feature(WorldMapFeature Value) : UnitWorldModifierCondition;

    public sealed record Fortification : UnitWorldModifierCondition;

    public sealed record Position(GridPosition Value) : UnitWorldModifierCondition;

    public sealed record Nearby(UnitModifierDefinitionId ModifierId, int Radius, bool IsHostile) : UnitWorldModifierCondition;
}
