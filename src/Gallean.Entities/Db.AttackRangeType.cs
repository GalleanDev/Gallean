namespace Gallean.Entities;

public static partial class Db
{
    public enum AttackRangeType
    {
        Any,
        Adjacent,
        Uncovered,
        AdjacentUncovered,
        AdjacentFromAnyLine,
        NearFlank,
        AnyFromFrontLine,
        NearestLineOrAny,
        AdjacentAndUncovered,
        AdjacentPastSlowerLine,
        AdjacentAndBehind,
        None
    }
}
