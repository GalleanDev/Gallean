using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class BattleAttackCalculator
{
    // Only public area targets. Never inspect a simulated step, shuffled order,
    // extra picks, intercepted targets or outcome events to predict a roll.
    internal static ImmutableArray<BattleHitChance> Preview(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        ImmutableArray<UnitAttackDefinition> attacks,
        IReadOnlyList<BattleAttackTarget> targets)
    {
        BattleUnitId[] ids = [.. targets.GetUnitIds()];
        if (ids.Length == 0 || attacks.IsEmpty)
        {
            return [];
        }

        BattleUnit attacker = state.GetUnit(attackerId);
        UnitAttackDefinition primary = attacks[0];
        UnitAttackStats stats = context.UnitStats.GetBattleAttackStats(state, attackerId, primary);
        TargetResolver.Context targeting = new(state, context, attacker, primary, stats);
        ImmutableArray<BattleHitChance>.Builder chances = ImmutableArray.CreateBuilder<BattleHitChance>();

        for (int index = 0; index < ids.Length; index++)
        {
            BattleUnit target = state.GetUnit(ids[index]);
            (int cover, bool variableCover) = TargetResolver.GetCover(target.Id, ids, targeting);
            int reduction = 0;
            int start = chances.Count;

            for (int step = 0; step < attacks.Length; step++)
            {
                UnitAttackDefinition attack = attacks[step];
                UnitAttackStats current = step == 0 ? stats : context.UnitStats.GetBattleAttackStats(state, attackerId, attack);
                IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);
                UnitWard? ward = null;
                decimal? percent = 100;

                if (resolver is BattleAbstractAttackResolver standard)
                {
                    if (standard.CheckTarget(state, context, attackerId, target, attack, current) is not null)
                    {
                        // A failed validation skips ahead to the next attack in ResolveAttackStep.
                        reduction += current.AccuracyReductionPerTarget * ids.Length;
                        continue;
                    }

                    ward = BattleAbstractAttackResolver.GetBlockingWard(context, target, attack, current);
                    if (standard.CanMiss(attack.Type.GetInfo(), context.Globals))
                    {
                        bool variableCount = step > 0 && (ids.Length > 1 || stats.Reach.MaxTargets > 1);
                        if (variableCount && (attacker.EquipmentAttackIds.Contains(attack.Id) || current.AccuracyReductionPerTarget != 0 || reduction != 0))
                        {
                            percent = null;
                        }
                        else if (step == 0 && stats.Reach.Area is UnitAttackArea.All && stats.AccuracyReductionPerTarget != 0)
                        {
                            // Every target is equally likely to occupy each shuffled position.
                            percent = Enumerable.Range(0, ids.Length).Average(ChanceAt);
                        }
                        else
                        {
                            percent = ChanceAt(index);
                        }
                    }
                }
                else if (resolver is DoppelgangerAttackResolver)
                {
                    ward = BattleUnitWardCalculator.FindBlockingWard(target, attack, current, context.Definitions, context.Globals);
                }

                bool first = chances.Count == start;
                decimal? upper = first && variableCover && ward is null ? percent : null;
                if (ward is not null)
                {
                    percent = 0;
                }
                else if (first)
                {
                    percent = percent * (100 - cover) / 100;
                }

                chances.Add(new BattleHitChance(target.Id, attack.Type, current.Source, percent, ward, first ? cover : 0, !first)
                {
                    UpperPercent = upper,
                    Damage = step == 0 && percent > 0
                        ? PreviewDamage(state, context, attacker, target, primary, stats, index, ids.Length)
                        : null
                });

                if ((ward is not null && !attacker.EquipmentAttackIds.Contains(attack.Id)) ||
                    (cover == 100 && !variableCover) || resolver is not BattleAbstractAttackResolver)
                {
                    break;
                }

                reduction += current.AccuracyReductionPerTarget * ids.Length;

                decimal ChanceAt(int position)
                {
                    int penalty = reduction + current.AccuracyReductionPerTarget * position;
                    UnitAttackStats rolled = GetStepStats(state, context, attackerId, attack, current, penalty, position, ids.Length);
                    return HitCalculator.GetHitPercent(rolled.Accuracy);
                }
            }
        }

        return chances.ToImmutable();
    }

    private static BattleHitChance.DamageRange? PreviewDamage(
        BattleState state,
        IEngineContext context,
        BattleUnit attacker,
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats stats,
        int index,
        int count)
    {
        if (attack.Type is not (UnitAttackType.Damage or UnitAttackType.DrainLife or UnitAttackType.DrainLifeOverflow))
        {
            return null;
        }

        // Extra random targets can change the split. Never assume that the
        // dry-run target count will match the number selected by a real roll.
        UnitAttackArea area = stats.Reach.Area;
        if (stats.DamageRatio is UnitAttackDamageRatio.Split &&
            area is not (UnitAttackArea.Pattern or UnitAttackArea.All or UnitAttackArea.AllReachable or
                UnitAttackArea.NearestLineOrAll or UnitAttackArea.Block or UnitAttackArea.NearNeighbor or
                UnitAttackArea.NearLine or UnitAttackArea.NearPierce))
        {
            return null;
        }

        int armor = context.UnitStats.GetBattleUnitStats(state, target.Id).Armor;
        BattleSideModifiers modifiers = state.Modifiers.GetModifiers(attacker.Side);
        int minimum = int.MaxValue;
        int maximum = 0;

        // Only All shuffles guaranteed targets. Other areas append random
        // targets after them, preserving the selected target's position.
        int first = area is UnitAttackArea.All ? 0 : index;
        int last = area is UnitAttackArea.All ? count - 1 : index;

        for (int position = first; position <= last; position++)
        {
            double share = GetDamageShare(stats.DamageRatio, position, count, context.Globals);
            UnitAttackStats adjusted = share == stats.DamageShare ? stats : stats with { DamageShare = share };
            (int low, int high) = DamageCalculator.GetDamageRange(adjusted, armor, modifiers, context.Globals);
            minimum = Math.Min(minimum, low);
            maximum = Math.Max(maximum, high);
        }

        return new BattleHitChance.DamageRange(minimum, maximum);
    }
}
