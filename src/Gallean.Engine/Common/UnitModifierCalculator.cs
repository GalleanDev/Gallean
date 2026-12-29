using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitModifierCalculator
{
    private const int PercentMax = 100;

    public static ImmutableArray<UnitModifierEffects> GetEffects(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        return GetEffectsInternal(modifiers, definition, level, hitpoints, definitions, globals, false);
    }

    public static ImmutableArray<UnitModifierEffects> GetEffectsAtAnyHitpoints(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];

        return GetEffects(modifiers, modifierDefinitions, condition => CheckAtAnyHitpoints(condition, modifiers, definition, level, definitions), 0, false);
    }

    public static ImmutableArray<UnitModifierEffects> GetSecondaryAttackEffects(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        return GetEffectsInternal(modifiers, definition, level, hitpoints, definitions, globals, true);
    }

    public static UnitModifierEffects GetUnconditionalEffects(UnitModifier modifier, IGameDefinitionProvider definitions)
    {
        UnitModifierDefinition modifierDefinition = definitions.GetUnitModifier(modifier.DefinitionId);

        return ApplyMultiplier(modifier, modifierDefinition.Effects);
    }

    public static bool Compare(int value, int other, UnitModifierCondition.ComparisonType type)
    {
        return type switch
        {
            UnitModifierCondition.ComparisonType.Less => value < other,
            UnitModifierCondition.ComparisonType.LessOrEqual => value <= other,
            UnitModifierCondition.ComparisonType.Greater => value > other,
            UnitModifierCondition.ComparisonType.GreaterOrEqual => value >= other
        };
    }

    private static ImmutableArray<UnitModifierEffects> GetEffectsInternal(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals,
        bool isSecondaryAttack)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];

        if (modifiers.Any(HasStatCondition))
        {
            int maxHitpoints = UnitStatsCalculator.GetMaxHitpoints(definition, level, modifiers, definitions, globals);
            int woundPercent = (maxHitpoints - Math.Min(hitpoints, maxHitpoints)) * PercentMax / maxHitpoints;

            ImmutableArray<UnitModifier> otherModifiers = [.. modifiers.Where(modifier => !HasStatCondition(modifier))];
            UnitStats stats = UnitStatsCalculator.GetStats(definition, level, hitpoints, otherModifiers, definitions, globals);
            UnitAttacks attacks = UnitStatsCalculator.GetAttacks(definition, level, hitpoints, otherModifiers, definitions, globals);
            LeaderAbility abilities = UnitStatsCalculator.GetLeaderAbilities(definition, level, otherModifiers, definitions);
            UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
                definition,
                attacks.Attack,
                level,
                hitpoints,
                otherModifiers,
                abilities,
                definitions,
                globals);

            int leadership = UnitStatsCalculator.GetLeadership(definition, level, modifiers, definitions);

            return GetEffects(
                modifiers,
                modifierDefinitions,
                condition => Check(condition, modifiers, definition, level, hitpoints, maxHitpoints, stats, attacks, attackStats, leadership, definitions),
                woundPercent,
                isSecondaryAttack);
        }
        else if (modifierDefinitions.Any(modifier => modifier.ConditionalEffects.Any(DependsOnHitpoints)))
        {
            int maxHitpoints = UnitStatsCalculator.GetMaxHitpoints(definition, level, modifiers, definitions, globals);
            int woundPercent = (maxHitpoints - Math.Min(hitpoints, maxHitpoints)) * PercentMax / maxHitpoints;

            return GetEffects(
                modifiers,
                modifierDefinitions,
                condition => CheckAtAnyStats(condition, modifiers, definition, level, hitpoints, maxHitpoints, definitions),
                woundPercent,
                isSecondaryAttack);
        }
        else
        {
            return GetEffects(
                modifiers,
                modifierDefinitions,
                condition => CheckAtAnyHitpoints(condition, modifiers, definition, level, definitions),
                0,
                isSecondaryAttack);
        }

        bool HasStatCondition(UnitModifier modifier)
        {
            UnitModifierDefinition modifierDefinition = definitions.GetUnitModifier(modifier.DefinitionId);

            return modifierDefinition.ConditionalEffects.Any(DependsOnStats);
        }

        static bool DependsOnStats(UnitModifierConditionalEffects effects)
        {
            return effects.Conditions.Any(AffectsStats);
        }

        static bool AffectsStats(UnitModifierCondition condition)
        {
            return condition switch
            {
                UnitModifierCondition.Armor => true,
                UnitModifierCondition.Initiative => true,
                UnitModifierCondition.Damage => true,
                UnitModifierCondition.Accuracy => true,
                UnitModifierCondition.Leadership => true,
                UnitModifierCondition.AttackClass => true,
                UnitModifierCondition.AttackReach => true,
                UnitModifierCondition.AttackSource => true,
                UnitModifierCondition.SecondaryAttackClass => true,
                UnitModifierCondition.NoSecondaryAttack => true,
                UnitModifierCondition.Hitpoints => false,
                UnitModifierCondition.HitpointsPercent => false,
                UnitModifierCondition.Size => false,
                UnitModifierCondition.LeaderCategory => false,
                UnitModifierCondition.Unit => false,
                UnitModifierCondition.HasModifier => false,
                UnitModifierCondition.NoModifier => false,
                UnitModifierCondition.NoLeaderAbility => false,
                UnitModifierCondition.Level => false,
                UnitModifierCondition.BehindFrontLine => false,
                UnitModifierCondition.Transformed => false
            };
        }

        static bool DependsOnHitpoints(UnitModifierConditionalEffects effects)
        {
            return effects.IsWoundScaled || effects.Conditions.Any(AffectsHitpoints);
        }

        static bool AffectsHitpoints(UnitModifierCondition condition)
        {
            return condition switch
            {
                UnitModifierCondition.Hitpoints => true,
                UnitModifierCondition.HitpointsPercent => true,
                UnitModifierCondition.Armor => true,
                UnitModifierCondition.Initiative => true,
                UnitModifierCondition.Damage => true,
                UnitModifierCondition.Accuracy => true,
                UnitModifierCondition.Leadership => true,
                UnitModifierCondition.AttackClass => true,
                UnitModifierCondition.AttackReach => true,
                UnitModifierCondition.AttackSource => true,
                UnitModifierCondition.SecondaryAttackClass => true,
                UnitModifierCondition.NoSecondaryAttack => true,
                UnitModifierCondition.Size => false,
                UnitModifierCondition.LeaderCategory => false,
                UnitModifierCondition.Unit => false,
                UnitModifierCondition.HasModifier => false,
                UnitModifierCondition.NoModifier => false,
                UnitModifierCondition.NoLeaderAbility => false,
                UnitModifierCondition.Level => false,
                UnitModifierCondition.BehindFrontLine => false,
                UnitModifierCondition.Transformed => false
            };
        }
    }

    private static ImmutableArray<UnitModifierEffects> GetEffects(
        ImmutableArray<UnitModifier> modifiers,
        ImmutableArray<UnitModifierDefinition> modifierDefinitions,
        Func<UnitModifierCondition, bool> conditionFunc,
        int woundPercent,
        bool isSecondaryAttack)
    {
        int resistancePercent = GetWeakenSpellResistancePercent(modifierDefinitions);
        int strengthPercent = GetBoostSpellStrengthPercent(modifiers, modifierDefinitions, resistancePercent);
        ImmutableArray<UnitModifierEffects>.Builder effects = ImmutableArray.CreateBuilder<UnitModifierEffects>();

        foreach ((UnitModifier modifier, UnitModifierDefinition modifierDefinition) in modifiers.Zip(modifierDefinitions))
        {
            if (modifier.Source != UnitModifierSource.Spell || strengthPercent > -PercentMax)
            {
                if (!isSecondaryAttack)
                {
                    effects.Add(ApplyModifier(modifier, modifierDefinition.Effects, resistancePercent, strengthPercent));
                }

                foreach (UnitModifierConditionalEffects conditionalEffects in modifierDefinition.ConditionalEffects)
                {
                    if (conditionalEffects.IsSecondaryAttack == isSecondaryAttack && conditionalEffects.Conditions.All(conditionFunc))
                    {
                        UnitModifierEffects woundEffects = ApplyWounds(conditionalEffects, woundPercent);

                        effects.Add(ApplyModifier(modifier, woundEffects, resistancePercent, strengthPercent));
                    }
                }
            }
        }

        return effects.ToImmutable();
    }

    private static int GetWeakenSpellResistancePercent(ImmutableArray<UnitModifierDefinition> modifierDefinitions)
    {
        int resistancePercent = modifierDefinitions.Sum(modifierDefinition => modifierDefinition.Effects.WeakenSpellResistancePercent);

        return Math.Clamp(resistancePercent, 0, PercentMax);
    }

    private static int GetBoostSpellStrengthPercent(
        ImmutableArray<UnitModifier> modifiers,
        ImmutableArray<UnitModifierDefinition> modifierDefinitions,
        int resistancePercent)
    {
        int strengthPercent = 0;

        foreach ((UnitModifier modifier, UnitModifierDefinition modifierDefinition) in modifiers.Zip(modifierDefinitions))
        {
            UnitModifierEffects effects = ApplyWeakenSpellResistance(modifier, ApplyMultiplier(modifier, modifierDefinition.Effects), resistancePercent);

            strengthPercent += effects.BoostSpellStrengthPercent;
        }

        return Math.Clamp(strengthPercent, -PercentMax, PercentMax);
    }

    private static UnitModifierEffects ApplyModifier(UnitModifier modifier, UnitModifierEffects effects, int resistancePercent, int strengthPercent)
    {
        UnitModifierEffects result = ApplyMultiplier(modifier, effects);
        result = ApplyWeakenSpellResistance(modifier, result, resistancePercent);
        result = ApplyBoostSpellStrength(modifier, result, strengthPercent);

        return result;
    }

    private static UnitModifierEffects ApplyWounds(UnitModifierConditionalEffects conditionalEffects, int woundPercent)
    {
        if (conditionalEffects.IsWoundScaled)
        {
            return Scale(conditionalEffects.Effects, woundPercent);
        }
        else
        {
            return conditionalEffects.Effects;
        }
    }

    private static UnitModifierEffects ApplyMultiplier(UnitModifier modifier, UnitModifierEffects effects)
    {
        if (modifier.Multiplier is not null)
        {
            return Scale(effects, modifier.Multiplier.Value * PercentMax);
        }
        else
        {
            return effects;
        }
    }

    private static UnitModifierEffects ApplyWeakenSpellResistance(UnitModifier modifier, UnitModifierEffects effects, int resistancePercent)
    {
        if (modifier.Source == UnitModifierSource.WeakenSpell && resistancePercent > 0)
        {
            return Scale(effects, PercentMax - resistancePercent);
        }
        else
        {
            return effects;
        }
    }

    private static UnitModifierEffects ApplyBoostSpellStrength(UnitModifier modifier, UnitModifierEffects effects, int strengthPercent)
    {
        if (modifier.Source == UnitModifierSource.Spell && strengthPercent != 0)
        {
            return Scale(effects, PercentMax + strengthPercent);
        }
        else
        {
            return effects;
        }
    }

    private static UnitModifierEffects Scale(UnitModifierEffects effects, int percent)
    {
        return effects with
        {
            MaxMovement = ScaleStat(effects.MaxMovement, percent),
            Leadership = ScaleStat(effects.Leadership, percent),
            VisionRadius = ScaleStat(effects.VisionRadius, percent),
            Negotiate = ScaleStat(effects.Negotiate, percent),
            Hitpoints = ScaleStat(effects.Hitpoints, percent),
            RegenerationPercent = ScaleValue(effects.RegenerationPercent, percent),
            Armor = ScaleStat(effects.Armor, percent),
            Initiative = ScaleStat(effects.Initiative, percent),
            ExperienceKilled = ScaleStat(effects.ExperienceKilled, percent),
            ExperienceNextLevel = ScaleStat(effects.ExperienceNextLevel, percent),
            ExperienceGainedPercent = ScaleValue(effects.ExperienceGainedPercent, percent),
            Damage = ScaleStat(effects.Damage, percent),
            Accuracy = ScaleStat(effects.Accuracy, percent),
            Heal = ScaleStat(effects.Heal, percent),
            DrainPercent = ScaleValue(effects.DrainPercent, percent),
            CriticalHitDamagePercent = ScaleValue(effects.CriticalHitDamagePercent, percent),
            CriticalHitAccuracy = ScaleValue(effects.CriticalHitAccuracy, percent),
            ReduceLevelExperience = ScaleValue(effects.ReduceLevelExperience, percent),
            ReduceLevelCount = ScaleValue(effects.ReduceLevelCount, percent),
            ReduceLevelResistancePercent = ScaleValue(effects.ReduceLevelResistancePercent, percent),
            AttackProtectionPercent = ScaleValue(effects.AttackProtectionPercent, percent),
            SummonLevelBonus = ScaleValue(effects.SummonLevelBonus, percent),
            DoppelgangerLevelBonus = ScaleValue(effects.DoppelgangerLevelBonus, percent),
            TransformSelfLevelBonus = ScaleValue(effects.TransformSelfLevelBonus, percent),
            SummonExperiencePercent = ScaleValue(effects.SummonExperiencePercent, percent),
            DoppelgangerExperiencePercent = ScaleValue(effects.DoppelgangerExperiencePercent, percent),
            TransformSelfExperiencePercent = ScaleValue(effects.TransformSelfExperiencePercent, percent),
            BoostSpellStrengthPercent = ScaleValue(effects.BoostSpellStrengthPercent, percent),
            PurchaseDiscountPercent = ScaleValue(effects.PurchaseDiscountPercent, percent),
            HealDiscountPercent = ScaleValue(effects.HealDiscountPercent, percent),
            ReviveDiscountPercent = ScaleValue(effects.ReviveDiscountPercent, percent),
            DowngradedWardSources = percent > 0 ? effects.DowngradedWardSources : []
        };
    }

    private static UnitStatModifier ScaleStat(UnitStatModifier modifier, int percent)
    {
        return new UnitStatModifier(ScaleValue(modifier.Flat, percent), ScalePercent(modifier.Percent, percent), ScaleValue(modifier.CompoundPercent, percent));
    }

    private static int ScaleValue(int value, int percent)
    {
        return value * percent / PercentMax;
    }

    private static decimal ScalePercent(decimal value, int percent)
    {
        return decimal.Truncate(value * percent / PercentMax);
    }

    private static bool HasLeaderAbility(
        LeaderAbility ability,
        UnitDefinition definition,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];
        ImmutableArray<UnitModifierEffects> unconditionalEffects = GetEffects(modifiers, modifierDefinitions, _ => false, 0, false);
        LeaderAbility abilities = definition.LeaderAbilities;

        foreach (UnitModifierEffects effects in unconditionalEffects)
        {
            abilities |= effects.LeaderAbilities;
        }

        return abilities.HasFlag(ability);
    }

    private static bool Check(
        UnitModifierCondition condition,
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        int maxHitpoints,
        UnitStats stats,
        UnitAttacks attacks,
        UnitAttackStats attackStats,
        int leadership,
        IGameDefinitionProvider definitions)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent hitpointsPercent => Compare(hitpoints * 100, hitpointsPercent.Percent * maxHitpoints, hitpointsPercent.Comparison),
            UnitModifierCondition.Hitpoints hitpointsCondition => Compare(hitpoints, hitpointsCondition.Value, hitpointsCondition.Comparison),
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison),
            UnitModifierCondition.Size size => definition.IsLarge == size.IsLarge,
            UnitModifierCondition.LeaderCategory leaderCategory => definition.LeaderCategory == leaderCategory.Category,
            UnitModifierCondition.Unit unit => definition.Id == unit.UnitId,
            UnitModifierCondition.HasModifier hasModifier => modifiers.Any(modifier => modifier.DefinitionId == hasModifier.ModifierId),
            UnitModifierCondition.NoModifier noModifier => modifiers.All(modifier => modifier.DefinitionId != noModifier.ModifierId),
            UnitModifierCondition.NoLeaderAbility noLeaderAbility => !HasLeaderAbility(noLeaderAbility.Ability, definition, modifiers, definitions),
            UnitModifierCondition.Armor armor => Compare(stats.Armor, armor.Value, armor.Comparison),
            UnitModifierCondition.Initiative initiative => Compare(stats.Initiative, initiative.Value, initiative.Comparison),
            UnitModifierCondition.Damage damage => Compare(attackStats.Damage, damage.Value, damage.Comparison),
            UnitModifierCondition.Accuracy accuracy => Compare(attackStats.Accuracy, accuracy.Value, accuracy.Comparison),
            UnitModifierCondition.Leadership leadershipCondition => Compare(leadership, leadershipCondition.Value, leadershipCondition.Comparison),
            UnitModifierCondition.AttackClass attackClass => attacks.Attack.Type == attackClass.Type,
            UnitModifierCondition.AttackReach attackReach => attackStats.Reach == attackReach.Reach,
            UnitModifierCondition.AttackSource attackSource => attackStats.Source == attackSource.Source,
            UnitModifierCondition.SecondaryAttackClass secondaryAttackClass => attacks.SecondaryAttack?.Type == secondaryAttackClass.Type,
            UnitModifierCondition.NoSecondaryAttack => attacks.SecondaryAttack is null,
            UnitModifierCondition.BehindFrontLine => false,
            UnitModifierCondition.Transformed => false
        };
    }

    private static bool CheckAtAnyStats(
        UnitModifierCondition condition,
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        int maxHitpoints,
        IGameDefinitionProvider definitions)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent hitpointsPercent => Compare(hitpoints * 100, hitpointsPercent.Percent * maxHitpoints, hitpointsPercent.Comparison),
            UnitModifierCondition.Hitpoints hitpointsCondition => Compare(hitpoints, hitpointsCondition.Value, hitpointsCondition.Comparison),
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison),
            UnitModifierCondition.Size size => definition.IsLarge == size.IsLarge,
            UnitModifierCondition.LeaderCategory leaderCategory => definition.LeaderCategory == leaderCategory.Category,
            UnitModifierCondition.Unit unit => definition.Id == unit.UnitId,
            UnitModifierCondition.HasModifier hasModifier => modifiers.Any(modifier => modifier.DefinitionId == hasModifier.ModifierId),
            UnitModifierCondition.NoModifier noModifier => modifiers.All(modifier => modifier.DefinitionId != noModifier.ModifierId),
            UnitModifierCondition.NoLeaderAbility noLeaderAbility => !HasLeaderAbility(noLeaderAbility.Ability, definition, modifiers, definitions),
            UnitModifierCondition.Armor => false,
            UnitModifierCondition.Initiative => false,
            UnitModifierCondition.Damage => false,
            UnitModifierCondition.Accuracy => false,
            UnitModifierCondition.Leadership => false,
            UnitModifierCondition.AttackClass => false,
            UnitModifierCondition.AttackReach => false,
            UnitModifierCondition.AttackSource => false,
            UnitModifierCondition.SecondaryAttackClass => false,
            UnitModifierCondition.NoSecondaryAttack => false,
            UnitModifierCondition.BehindFrontLine => false,
            UnitModifierCondition.Transformed => false
        };
    }

    private static bool CheckAtAnyHitpoints(
        UnitModifierCondition condition,
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        IGameDefinitionProvider definitions)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent => false,
            UnitModifierCondition.Hitpoints => false,
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison),
            UnitModifierCondition.Size size => definition.IsLarge == size.IsLarge,
            UnitModifierCondition.LeaderCategory leaderCategory => definition.LeaderCategory == leaderCategory.Category,
            UnitModifierCondition.Unit unit => definition.Id == unit.UnitId,
            UnitModifierCondition.HasModifier hasModifier => modifiers.Any(modifier => modifier.DefinitionId == hasModifier.ModifierId),
            UnitModifierCondition.NoModifier noModifier => modifiers.All(modifier => modifier.DefinitionId != noModifier.ModifierId),
            UnitModifierCondition.NoLeaderAbility noLeaderAbility => !HasLeaderAbility(noLeaderAbility.Ability, definition, modifiers, definitions),
            UnitModifierCondition.Armor => false,
            UnitModifierCondition.Initiative => false,
            UnitModifierCondition.Damage => false,
            UnitModifierCondition.Accuracy => false,
            UnitModifierCondition.Leadership => false,
            UnitModifierCondition.AttackClass => false,
            UnitModifierCondition.AttackReach => false,
            UnitModifierCondition.AttackSource => false,
            UnitModifierCondition.SecondaryAttackClass => false,
            UnitModifierCondition.NoSecondaryAttack => false,
            UnitModifierCondition.BehindFrontLine => false,
            UnitModifierCondition.Transformed => false
        };
    }
}
