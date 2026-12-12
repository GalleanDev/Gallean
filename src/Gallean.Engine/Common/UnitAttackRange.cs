namespace Gallean.Engine;

public enum UnitAttackRange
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
