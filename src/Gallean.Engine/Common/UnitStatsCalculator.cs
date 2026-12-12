using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitStatsCalculator
{
    public static UnitStats GetStats(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);

        UnitStats stats = new(
            definition.MaxHitpoints + upgrade.MaxHitpoints,
            definition.Armor + upgrade.Armor,
            definition.Regeneration + upgrade.Regeneration,
            definition.Attack.Initiative + upgrade.Initiative,
            definition.ExperienceKilled + upgrade.ExperienceKilled,
            definition.ExperienceNextLevel + upgrade.ExperienceNextLevel);

        stats = ApplyModifiers(stats, modifiers, definitions, globals);

        return stats with
        {
            MaxHitpoints = Math.Min(stats.MaxHitpoints, globals.MaxHitpoints),
            Armor = Math.Min(stats.Armor, globals.MaxArmor),
            Initiative = Math.Min(stats.Initiative, globals.MaxAttackInitiative)
        };
    }

    public static int GetLeadership(
        UnitDefinition definition,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];
        ImmutableArray<UnitStatModifier> leadershipModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.Leadership)];

        return UnitStatModifierCalculator.ApplyStat(leadershipModifiers, definition.Leadership ?? 0, 1, GridPosition.Count, UnitModifierStackingType.Chain);
    }

    public static int GetMaxMovementPoints(
        UnitDefinition definition,
        int level,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);

        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];
        ImmutableArray<UnitStatModifier> movementModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.MaxMovement)];

        int movement = (definition.MovementPoints ?? 0) + upgrade.MovementPoints;
        movement = UnitStatModifierCalculator.ApplyStat(movementModifiers, movement, globals.MinStackMovement, globals.MaxStackMovement, globals.ModifierStacking.MaxMovement);
        movement = Math.Min(movement, globals.MaxStackMovement);

        return movement;
    }

    public static LeaderAbility GetLeaderAbilities(
        UnitDefinition definition,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        LeaderAbility abilities = definition.LeaderAbilities;

        foreach (UnitModifier modifier in modifiers)
        {
            UnitModifierDefinition modifierDefinition = definitions.GetUnitModifier(modifier.DefinitionId);
            abilities |= modifierDefinition.LeaderAbilities;
        }

        return abilities;
    }

    public static int GetVisionRadius(
        UnitDefinition definition,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];
        ImmutableArray<UnitStatModifier> visionRadiusModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.VisionRadius)];

        int visionRadius = definition.VisionRadius ?? 0;
        visionRadius = UnitStatModifierCalculator.ApplyStat(visionRadiusModifiers, visionRadius, globals.MinStackVisionRadius, globals.MaxStackVisionRadius, globals.ModifierStacking.VisionRadius);
        visionRadius = Math.Clamp(visionRadius, globals.MinStackVisionRadius, globals.MaxStackVisionRadius);

        return visionRadius;
    }

    public static int GetNegotiate(
        UnitDefinition definition,
        int level,
        IGameDefinitionProvider definitions)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);

        return (definition.Negotiate ?? 0) + upgrade.Negotiate;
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
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitWard>.Builder wards = ImmutableArray.CreateBuilder<UnitWard>();

        wards.AddRange(definition.Wards);

        foreach (UnitModifier modifier in modifiers)
        {
            UnitModifierDefinition modifierDefinition = definitions.GetUnitModifier(modifier.DefinitionId);
            wards.AddRange(modifierDefinition.Wards);
        }

        return wards.ToImmutable();
    }

    private static UnitStats ApplyModifiers(
        UnitStats stats,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitModifierStacking modifierStacking = globals.ModifierStacking;
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];
        ImmutableArray<UnitStatModifier> hitpointsModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.Hitpoints)];
        ImmutableArray<UnitStatModifier> armorModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.Armor)];
        ImmutableArray<UnitStatModifier> initiativeModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.Initiative)];
        ImmutableArray<int> regenerationModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.RegenerationPercent)];

        return stats with
        {
            MaxHitpoints = UnitStatModifierCalculator.ApplyStat(
                hitpointsModifiers, stats.MaxHitpoints, globals.MinHitpoints, globals.MaxHitpoints, modifierStacking.Hitpoints),
            Armor = UnitStatModifierCalculator.ApplyStat(
                armorModifiers, stats.Armor, globals.MinArmor, globals.MaxArmor, modifierStacking.Armor),
            Regeneration = UnitStatModifierCalculator.ApplyRate(
                regenerationModifiers, stats.Regeneration, modifierStacking.RegenerationPercent),
            Initiative = UnitStatModifierCalculator.ApplyStat(
                initiativeModifiers, stats.Initiative, globals.MinAttackInitiative, globals.MaxAttackInitiative, modifierStacking.Initiative)
        };
    }
}
