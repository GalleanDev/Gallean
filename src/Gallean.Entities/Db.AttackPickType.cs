namespace Gallean.Entities;

public static partial class Db
{
    public enum AttackPickType
    {
        LineNeighbor,
        LineNeighborBothLines,
        Neighbor,
        Any,
        AnyExceptAttacker,
        BackLineFirst
    }
}
