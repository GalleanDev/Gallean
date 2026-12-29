namespace Gallean.Entities;

public static partial class Db
{
    public enum UnitWorldModifierConditionType
    {
        Lord,
        Terrain,
        OwnTerrain,
        Ground,
        Fortification,
        Ruin,
        Position,
        Nearby,
        NearbyRuin,
        NearbyFortification,
        NearbyResourceNode,
        EquipmentItem,
        EquipmentOccupied,
        EquipmentEmpty,
        EquipmentValue,
        Pick,
        TotalExperience,
        ScenarioVariable
    }
}
