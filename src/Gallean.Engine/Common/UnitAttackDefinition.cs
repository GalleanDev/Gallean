using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record UnitAttackDefinition(
    UnitAttackDefinitionId Id,
    GlobalTextId NameTextId,
    UnitAttackType Type,
    UnitAttackSource Source,
    int Initiative,
    int Accuracy,
    UnitAttackReach Reach,
    int Damage,
    int Heal,
    int Level,
    bool IsInfinite,
    ImmutableArray<UnitDefinitionId> SummonUnitIds,
    ImmutableArray<UnitDefinitionId> TransformUnitIds,
    bool HasCriticalHit,
    int? CriticalHitDamagePercent,
    int? CriticalHitAccuracy,
    UnitAttackDamageRatio DamageRatio,
    UnitAttackDefinitionId? AlternativeAttackId,
    ImmutableArray<UnitModifierDefinitionId> WardModifierIds)
{
    public bool Equals(UnitAttackDefinition? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Id == other.Id &&
               NameTextId == other.NameTextId &&
               Type == other.Type &&
               Source == other.Source &&
               Initiative == other.Initiative &&
               Accuracy == other.Accuracy &&
               Reach == other.Reach &&
               Damage == other.Damage &&
               Heal == other.Heal &&
               Level == other.Level &&
               IsInfinite == other.IsInfinite &&
               SummonUnitIds.SequenceEqual(other.SummonUnitIds) &&
               TransformUnitIds.SequenceEqual(other.TransformUnitIds) &&
               HasCriticalHit == other.HasCriticalHit &&
               CriticalHitDamagePercent == other.CriticalHitDamagePercent &&
               CriticalHitAccuracy == other.CriticalHitAccuracy &&
               DamageRatio == other.DamageRatio &&
               AlternativeAttackId == other.AlternativeAttackId &&
               WardModifierIds.SequenceEqual(other.WardModifierIds);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Id);
        hash.Add(NameTextId);
        hash.Add(Type);
        hash.Add(Source);
        hash.Add(Initiative);
        hash.Add(Accuracy);
        hash.Add(Reach);
        hash.Add(Damage);
        hash.Add(Heal);
        hash.Add(Level);
        hash.Add(IsInfinite);
        hash.AddSequence(SummonUnitIds);
        hash.AddSequence(TransformUnitIds);
        hash.Add(HasCriticalHit);
        hash.Add(CriticalHitDamagePercent);
        hash.Add(CriticalHitAccuracy);
        hash.Add(DamageRatio);
        hash.Add(AlternativeAttackId);
        hash.AddSequence(WardModifierIds);

        return hash.ToHashCode();
    }
}
