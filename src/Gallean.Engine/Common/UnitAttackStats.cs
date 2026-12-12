namespace Gallean.Engine;

public sealed record UnitAttackStats(
    UnitAttackSource Source,
    UnitAttackReach Reach,
    bool IsInfinite,
    int Accuracy,
    int AccuracyReductionPerTarget,
    int Damage,
    int MaxDamage,
    int Heal,
    int DrainPercent,
    int IncreaseDamagePercent,
    int ReduceDamagePercent,
    int ReduceInitiativePercent,
    int CriticalHitDamagePercent,
    int CriticalHitAccuracy,
    UnitAttackDamageRatio DamageRatio,
    double DamageShare);
