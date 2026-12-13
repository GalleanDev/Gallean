using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record UnitAttackStats(
    UnitAttackSource Source,
    UnitAttackReach Reach,
    bool IsInfinite,
    int InfiniteChancePercent,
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
    int CriticalHitDamage,
    UnitAttackDamageRatio DamageRatio,
    double DamageShare,
    ImmutableArray<UnitModifierDefinitionId> WardModifierIds)
{
    public bool Equals(UnitAttackStats? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Source == other.Source &&
               Reach == other.Reach &&
               IsInfinite == other.IsInfinite &&
               InfiniteChancePercent == other.InfiniteChancePercent &&
               Accuracy == other.Accuracy &&
               AccuracyReductionPerTarget == other.AccuracyReductionPerTarget &&
               Damage == other.Damage &&
               MaxDamage == other.MaxDamage &&
               Heal == other.Heal &&
               DrainPercent == other.DrainPercent &&
               IncreaseDamagePercent == other.IncreaseDamagePercent &&
               ReduceDamagePercent == other.ReduceDamagePercent &&
               ReduceInitiativePercent == other.ReduceInitiativePercent &&
               CriticalHitDamagePercent == other.CriticalHitDamagePercent &&
               CriticalHitAccuracy == other.CriticalHitAccuracy &&
               CriticalHitDamage == other.CriticalHitDamage &&
               DamageRatio == other.DamageRatio &&
               DamageShare.Equals(other.DamageShare) &&
               WardModifierIds.SequenceEqual(other.WardModifierIds);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Source);
        hash.Add(Reach);
        hash.Add(IsInfinite);
        hash.Add(InfiniteChancePercent);
        hash.Add(Accuracy);
        hash.Add(AccuracyReductionPerTarget);
        hash.Add(Damage);
        hash.Add(MaxDamage);
        hash.Add(Heal);
        hash.Add(DrainPercent);
        hash.Add(IncreaseDamagePercent);
        hash.Add(ReduceDamagePercent);
        hash.Add(ReduceInitiativePercent);
        hash.Add(CriticalHitDamagePercent);
        hash.Add(CriticalHitAccuracy);
        hash.Add(CriticalHitDamage);
        hash.Add(DamageRatio);
        hash.Add(DamageShare);
        hash.AddSequence(WardModifierIds);

        return hash.ToHashCode();
    }
}
