namespace Gallean.Engine;

public sealed record UnitAttackReachTile(
    GridPosition Position,
    bool IsOccupied,
    UnitAttackReachability Reachability,
    UnitAttackHitType Hit);
