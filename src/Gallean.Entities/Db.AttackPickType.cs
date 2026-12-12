namespace Gallean.Entities;

public static partial class Db
{
    public enum AttackPickType
    {
        LineNeighbor,
        Neighbor,
        Any,
        AnyExceptAttacker,
        BackLineFirst
    }
}
