namespace Gallean.Entities;

public static partial class Db
{
    public enum AttackAreaType
    {
        All,
        AllReachable,
        NearestLineOrAll,
        Pattern,
        Block,
        NearNeighbor,
        NearLine,
        NearPierce,
        Pierce,
        RandomPick,
        SlowerUnits,
        WhenWounded
    }
}
