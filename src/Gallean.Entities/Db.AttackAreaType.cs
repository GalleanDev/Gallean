namespace Gallean.Entities;

public static partial class Db
{
    public enum AttackAreaType
    {
        All,
        AllReachable,
        Pattern,
        Block,
        NearNeighbor,
        NearPierce,
        Pierce,
        RandomPick,
        SlowerUnits,
        WhenWounded
    }
}
