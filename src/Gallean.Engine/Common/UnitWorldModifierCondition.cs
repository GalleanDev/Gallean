namespace Gallean.Engine;

public closed record UnitWorldModifierCondition
{
    public sealed record Lord(LordCategory Category) : UnitWorldModifierCondition;

    public sealed record Terrain(WorldMapTerrain Value) : UnitWorldModifierCondition;

    public sealed record OwnTerrain : UnitWorldModifierCondition;

    public sealed record Feature(WorldMapFeature Value) : UnitWorldModifierCondition;

    public sealed record Fortification : UnitWorldModifierCondition;

    public sealed record Ruin : UnitWorldModifierCondition;

    public sealed record Position(GridPosition Value) : UnitWorldModifierCondition;

    public sealed record Nearby(UnitModifierDefinitionId ModifierId, int Radius, bool IsHostile) : UnitWorldModifierCondition;

    public sealed record NearbyRuin(int Radius) : UnitWorldModifierCondition;

    public sealed record NearbyFortification(int Radius) : UnitWorldModifierCondition;

    public sealed record NearbyResourceNode(int Radius) : UnitWorldModifierCondition;

    public sealed record EquipmentItem(LeaderEquipmentSlot Slot, ItemDefinitionId ItemId) : UnitWorldModifierCondition;

    public sealed record EquipmentOccupied(LeaderEquipmentSlot Slot) : UnitWorldModifierCondition;

    public sealed record EquipmentEmpty(LeaderEquipmentSlot Slot) : UnitWorldModifierCondition;

    public sealed record Pick(int Index, int Count) : UnitWorldModifierCondition;
}
