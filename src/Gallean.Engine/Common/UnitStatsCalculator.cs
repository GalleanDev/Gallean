using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitStatsCalculator
{
    public static UnitStats GetBaseStats(
        UnitDefinition definition,
        int level,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        return GetStatsInternal(definition, level, [], definitions, globals);
    }

    public static UnitStats GetStats(
        UnitDefinition definition,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(modifiers, definition, level, hitpoints, definitions, globals);

        return GetStatsInternal(definition, level, effects, definitions, globals);
    }

    public static int GetMaxHitpoints(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(modifiers, definition, level, definitions);
        UnitStats stats = GetStatsInternal(definition, level, effects, definitions, globals);

        return stats.MaxHitpoints;
    }

    public static UnitAttacks GetAttacks(
        UnitDefinition definition,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects =
            UnitModifierCalculator.GetEffects(modifiers, definition, level, hitpoints, definitions, globals);
        ImmutableArray<UnitModifierEffects> secondaryAttackEffects =
            UnitModifierCalculator.GetSecondaryAttackEffects(modifiers, definition, level, hitpoints, definitions, globals);

        UnitAttacks attacks = new(
            GetAttack(definition, effects, definitions),
            GetSecondaryAttack(definition, secondaryAttackEffects, definitions));

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.AttackConversion is { } conversion)
            {
                attacks = UnitAttacksCalculator.Convert(attacks, conversion, definition, level, hitpoints, definitions, globals);
            }
        }

        return attacks;
    }

    private static UnitAttackDefinition GetAttack(
        UnitDefinition definition,
        ImmutableArray<UnitModifierEffects> effects,
        IGameDefinitionProvider definitions)
    {
        UnitAttackDefinitionId? attackId = GetAttackId(effects);
        UnitAttackType? attackType = GetAttackType(effects);
        UnitAttackDefinition attack;

        if (attackId is not null)
        {
            attack = definitions.GetAttack(attackId.Value);
        }
        else
        {
            attack = definition.Attack;
        }

        if (attackType is not null)
        {
            return attack with { Type = attackType.Value };
        }
        else
        {
            return attack;
        }
    }

    private static UnitAttackDefinition? GetSecondaryAttack(
        UnitDefinition definition,
        ImmutableArray<UnitModifierEffects> effects,
        IGameDefinitionProvider definitions)
    {
        UnitAttackDefinition? attack = definition.SecondaryAttack;
        UnitAttackType? attackType = GetAttackType(effects);

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.AttackId is not null)
            {
                attack = definitions.GetAttack(modifierEffects.AttackId.Value);
            }
            else if (modifierEffects.RemoveSecondaryAttack)
            {
                attack = null;
            }
        }

        if (attack is not null && attackType is not null)
        {
            return attack with { Type = attackType.Value };
        }
        else
        {
            return attack;
        }
    }

    private static UnitAttackDefinitionId? GetAttackId(ImmutableArray<UnitModifierEffects> effects)
    {
        UnitAttackDefinitionId? attackId = null;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.AttackId is not null)
            {
                attackId = modifierEffects.AttackId;
            }
        }

        return attackId;
    }

    private static UnitAttackType? GetAttackType(ImmutableArray<UnitModifierEffects> effects)
    {
        UnitAttackType? attackType = null;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.AttackType is not null)
            {
                attackType = modifierEffects.AttackType;
            }
        }

        return attackType;
    }

    private static UnitStats GetStatsInternal(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifierEffects> effects,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);
        UnitAttackDefinition attack = GetAttack(definition, effects, definitions);
        UnitDynamicUpgrade attackUpgrade = UnitDynamicUpgradeCalculator.CalculateForAttack(definition, attack, level, definitions);

        UnitStats stats = new(
            definition.MaxHitpoints + upgrade.MaxHitpoints,
            definition.Armor + upgrade.Armor,
            definition.Regeneration + upgrade.Regeneration,
            attack.Initiative + attackUpgrade.Initiative,
            definition.ExperienceKilled + upgrade.ExperienceKilled,
            definition.ExperienceNextLevel + upgrade.ExperienceNextLevel,
            definition.AttacksTwice);

        stats = ApplyModifiers(stats, effects, globals);

        return stats with
        {
            MaxHitpoints = Math.Min(stats.MaxHitpoints, globals.MaxHitpoints),
            Armor = Math.Min(stats.Armor, globals.MaxArmor),
            Initiative = Math.Min(stats.Initiative, globals.MaxAttackInitiative)
        };
    }

    public static int GetLeadership(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(modifiers, definition, level, definitions);
        ImmutableArray<UnitStatModifier> leadershipModifiers = [.. effects.Select(modifierEffects => modifierEffects.Leadership)];

        return UnitStatModifierCalculator.ApplyStat(leadershipModifiers, definition.Leadership ?? 0, 1, GridPosition.Count, UnitModifierStackingType.Chain);
    }

    public static int GetMaxMovementPoints(
        UnitDefinition definition,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);

        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(modifiers, definition, level, hitpoints, definitions, globals);
        ImmutableArray<UnitStatModifier> movementModifiers = [.. effects.Select(modifierEffects => modifierEffects.MaxMovement)];

        int movement = (definition.MovementPoints ?? 0) + upgrade.MovementPoints;
        movement = UnitStatModifierCalculator.ApplyStat(movementModifiers, movement, globals.MinStackMovement, globals.MaxStackMovement, globals.ModifierStacking.MaxMovement);
        movement = Math.Min(movement, globals.MaxStackMovement);

        return movement;
    }

    public static LeaderAbility GetLeaderAbilities(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(modifiers, definition, level, definitions);
        LeaderAbility abilities = definition.LeaderAbilities;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            abilities |= modifierEffects.LeaderAbilities;
        }

        return abilities;
    }

    public static UnitMoveAbility GetMoveAbility(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(modifiers, definition, level, definitions);
        UnitMoveAbility moveAbility = definition.MoveAbility;
        UnitMoveAbility removedMoveAbility = UnitMoveAbility.None;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            moveAbility |= modifierEffects.MoveAbility;
            removedMoveAbility |= modifierEffects.RemovedMoveAbility;
        }

        return moveAbility & ~removedMoveAbility;
    }

    public static int GetVisionRadius(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(modifiers, definition, level, definitions);
        ImmutableArray<UnitStatModifier> visionRadiusModifiers = [.. effects.Select(modifierEffects => modifierEffects.VisionRadius)];

        int visionRadius = definition.VisionRadius ?? 0;
        visionRadius = UnitStatModifierCalculator.ApplyStat(visionRadiusModifiers, visionRadius, globals.MinStackVisionRadius, globals.MaxStackVisionRadius, globals.ModifierStacking.VisionRadius);
        visionRadius = Math.Clamp(visionRadius, globals.MinStackVisionRadius, globals.MaxStackVisionRadius);

        return visionRadius;
    }

    public static int GetNegotiate(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(modifiers, definition, level, definitions);
        ImmutableArray<UnitStatModifier> negotiateModifiers = [.. effects.Select(modifierEffects => modifierEffects.Negotiate)];

        int negotiate = (definition.Negotiate ?? 0) + upgrade.Negotiate;

        return UnitStatModifierCalculator.ApplyStat(negotiateModifiers, negotiate, int.MinValue, int.MaxValue, UnitModifierStackingType.Chain);
    }

    public static UnitCosts GetCosts(
        UnitDefinition definition,
        int level,
        IGameDefinitionProvider definitions)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);

        return new UnitCosts(
            ResourceSetCalculator.Add(definition.PurchaseCost, upgrade.PurchaseCost),
            ResourceSetCalculator.Add(definition.ReviveCost, upgrade.ReviveCost),
            ResourceSetCalculator.Add(definition.HealCost, upgrade.HealCost),
            ResourceSetCalculator.Add(definition.TrainingCost, upgrade.TrainingCost));
    }

    public static ImmutableArray<UnitWard> GetWards(
        UnitDefinition definition,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(modifiers, definition, level, hitpoints, definitions, globals);
        ImmutableArray<UnitWard>.Builder wards = ImmutableArray.CreateBuilder<UnitWard>();

        wards.AddRange(definition.Wards);

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            wards.AddRange(modifierEffects.Wards);
        }

        return DowngradeWards(wards.ToImmutable(), effects);
    }

    public static ImmutableArray<UnitWard> GetModifierWards(
        UnitDefinition definition,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        UnitModifierDefinition modifierDefinition,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(modifiers, definition, level, hitpoints, definitions, globals);

        return DowngradeWards(modifierDefinition.Effects.Wards, effects);
    }

    private static ImmutableArray<UnitWard> DowngradeWards(ImmutableArray<UnitWard> wards, ImmutableArray<UnitModifierEffects> effects)
    {
        ImmutableArray<UnitWard>.Builder result = ImmutableArray.CreateBuilder<UnitWard>();

        foreach (UnitWard ward in wards)
        {
            UnitWard? resultWard;
            if (IsWardDowngraded(ward, effects))
            {
                resultWard = DowngradeWard(ward);
            }
            else
            {
                resultWard = ward;
            }

            if (resultWard is not null)
            {
                result.Add(resultWard);
            }
        }

        return result.ToImmutable();
    }

    private static bool IsWardDowngraded(UnitWard ward, ImmutableArray<UnitModifierEffects> effects)
    {
        return ward switch
        {
            UnitAttackClassWard => false,
            UnitAttackSourceWard sourceWard => IsSourceDowngraded(sourceWard.Source, effects)
        };
    }

    private static bool IsSourceDowngraded(UnitAttackSource source, ImmutableArray<UnitModifierEffects> effects)
    {
        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.DowngradedWardSources.Contains(source))
            {
                return true;
            }
        }

        return false;
    }

    private static UnitWard? DowngradeWard(UnitWard ward)
    {
        return ward.Category switch
        {
            UnitWardCategory.Once => null,
            UnitWardCategory.Always => ward with { Category = UnitWardCategory.Once }
        };
    }

    private static UnitStats ApplyModifiers(UnitStats stats, ImmutableArray<UnitModifierEffects> effects, GlobalVariables globals)
    {
        UnitModifierStacking modifierStacking = globals.ModifierStacking;
        ImmutableArray<UnitStatModifier> hitpointsModifiers = [.. effects.Select(modifierEffects => modifierEffects.Hitpoints)];
        ImmutableArray<UnitStatModifier> armorModifiers = [.. effects.Select(modifierEffects => modifierEffects.Armor)];
        ImmutableArray<UnitStatModifier> initiativeModifiers = [.. effects.Select(modifierEffects => modifierEffects.Initiative)];
        ImmutableArray<UnitStatModifier> experienceKilledModifiers = [.. effects.Select(modifierEffects => modifierEffects.ExperienceKilled)];
        ImmutableArray<UnitStatModifier> experienceNextLevelModifiers = [.. effects.Select(modifierEffects => modifierEffects.ExperienceNextLevel)];
        ImmutableArray<int> regenerationModifiers = [.. effects.Select(modifierEffects => modifierEffects.RegenerationPercent)];

        return stats with
        {
            MaxHitpoints = UnitStatModifierCalculator.ApplyStat(
                hitpointsModifiers, stats.MaxHitpoints, globals.MinHitpoints, globals.MaxHitpoints, modifierStacking.Hitpoints),
            Armor = UnitStatModifierCalculator.ApplyStat(
                armorModifiers, stats.Armor, globals.MinArmor, globals.MaxArmor, modifierStacking.Armor),
            Regeneration = UnitStatModifierCalculator.ApplyRate(
                regenerationModifiers, stats.Regeneration, modifierStacking.RegenerationPercent),
            Initiative = UnitStatModifierCalculator.ApplyStat(
                initiativeModifiers, stats.Initiative, globals.MinAttackInitiative, globals.MaxAttackInitiative, modifierStacking.Initiative),
            ExperienceKilled = UnitStatModifierCalculator.ApplyStat(
                experienceKilledModifiers, stats.ExperienceKilled, globals.MinExperienceKilled, int.MaxValue, modifierStacking.ExperienceKilled),
            ExperienceNextLevel = UnitStatModifierCalculator.ApplyStat(
                experienceNextLevelModifiers, stats.ExperienceNextLevel, globals.MinExperienceNextLevel, int.MaxValue, modifierStacking.ExperienceNextLevel),
            AttacksTwice = GetAttacksTwice(stats.AttacksTwice, effects)
        };
    }

    private static bool GetAttacksTwice(bool attacksTwice, ImmutableArray<UnitModifierEffects> effects)
    {
        foreach (UnitModifierEffects modifierEffects in effects)
        {
            attacksTwice = modifierEffects.AttacksTwice ?? attacksTwice;
        }

        return attacksTwice;
    }
}
