using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class LeaderUpgradeCalculator
{
    public static IEnumerable<WorldEvent> CreateUpgradeEvents(
        WorldStack stack,
        UnitGrid<WorldUnit> survivingUnits,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        (WorldUnit leader, GridPosition leaderPosition, UnitDefinition _) = stack.GetLeader(definitions);

        WorldUnit? survivingLeader = survivingUnits[leaderPosition];

        if (survivingLeader is null)
        {
            yield break;
        }

        int limit = globals.MaxLeaderAbilities;
        int upgradeCount = Math.Min(survivingLeader.Level, limit) - leader.Level;
        int remainingCount = limit - stack.PendingLeaderUpgrades;
        int grantedCount = Math.Min(upgradeCount, remainingCount);

        for (int i = 0; i < grantedCount; i++)
        {
            yield return new WorldLeaderUpgradeGrantedEvent(stack.Id);
        }
    }

    public static IReadOnlyList<LeaderUpgradeDefinition> GetAvailableUpgrades(
        WorldPlayer player,
        WorldUnit leader,
        IGameDefinitionProvider definitions,
        IUnitStatsProvider stats,
        GlobalVariables globals)
    {
        UnitDefinition leaderDefinition = definitions.GetUnit(leader.DefinitionId);
        ImmutableArray<UnitModifier> permanentModifiers = [.. leader.Modifiers.Where(IsPermanent)];
        LeaderAbility abilities = UnitStatsCalculator.GetLeaderAbilities(leaderDefinition, leader.Level, permanentModifiers, definitions);
        UnitMoveAbility moveAbilities = GetMoveAbilities(leaderDefinition, permanentModifiers, definitions);
        int leadership = stats.GetWorldUnitLeadership(leader);
        ImmutableArray<LeaderUpgradeDefinition> upgrades = definitions.GetLeaderUpgrades(player.LordId);

        List<LeaderUpgradeDefinition> available = [];

        foreach (LeaderUpgradeDefinition upgrade in upgrades)
        {
            if (CanApply(upgrade, leader, leaderDefinition, abilities, moveAbilities, leadership, definitions, globals))
            {
                available.Add(upgrade);
            }
        }

        return available;
    }

    private static bool CanApply(
        LeaderUpgradeDefinition upgrade,
        WorldUnit leader,
        UnitDefinition leaderDefinition,
        LeaderAbility abilities,
        UnitMoveAbility moveAbilities,
        int leadership,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        if (upgrade.MinLevel > leader.Level)
        {
            return false;
        }

        if (HasUpgrade(leader, upgrade))
        {
            return false;
        }

        if (upgrade.LeaderCategory is not null && upgrade.LeaderCategory != leaderDefinition.LeaderCategory)
        {
            return false;
        }

        LeaderUpgradeLimit? limit = globals.LeaderUpgradeLimit;

        if (limit is not null && limit.ModifierIds.Contains(upgrade.ModifierId) && !IsWithinLimit(leader, limit))
        {
            return false;
        }

        UnitModifierDefinition modifier = definitions.GetUnitModifier(upgrade.ModifierId);

        if ((modifier.Effects.LeaderAbilities & abilities) != LeaderAbility.None)
        {
            return false;
        }

        if ((modifier.Effects.MoveAbility & moveAbilities) != UnitMoveAbility.None)
        {
            return false;
        }

        if (modifier.Effects.Leadership.Flat > 0 && leadership >= GridPosition.Count)
        {
            return false;
        }

        return true;
    }

    private static bool HasUpgrade(WorldUnit leader, LeaderUpgradeDefinition upgrade)
    {
        return leader.Modifiers.Any(applied => applied.DefinitionId == upgrade.ModifierId);
    }

    private static bool IsPermanent(UnitModifier modifier)
    {
        return modifier.Source switch
        {
            UnitModifierSource.Unit => true,
            UnitModifierSource.Native => true,
            UnitModifierSource.Scenario => true,
            UnitModifierSource.Equipment => false,
            UnitModifierSource.Fortification => false,
            UnitModifierSource.Potion => false,
            UnitModifierSource.Spell => false,
            UnitModifierSource.Attack => false,
            UnitModifierSource.Group => false,
            UnitModifierSource.World => false,
            UnitModifierSource.WeakenSpell => false,
            UnitModifierSource.Chance => false,
            UnitModifierSource.Pick => false
        };
    }

    private static UnitMoveAbility GetMoveAbilities(
        UnitDefinition leaderDefinition,
        ImmutableArray<UnitModifier> modifiers,
        IGameDefinitionProvider definitions)
    {
        UnitMoveAbility moveAbilities = leaderDefinition.MoveAbility;

        foreach (UnitModifier modifier in modifiers)
        {
            UnitModifierDefinition modifierDefinition = definitions.GetUnitModifier(modifier.DefinitionId);

            moveAbilities |= modifierDefinition.Effects.MoveAbility;
        }

        return moveAbilities;
    }

    private static bool IsWithinLimit(WorldUnit leader, LeaderUpgradeLimit limit)
    {
        int modifierCount = limit.ModifierIds.Count(modifierId => leader.Modifiers.Any(applied => applied.DefinitionId == modifierId));

        if (modifierCount < limit.MinLevels.Length)
        {
            return leader.Level >= limit.MinLevels[modifierCount];
        }
        else
        {
            return false;
        }
    }

    public static LeaderUpgradeDefinition? GetPreferredUpgrade(IReadOnlyList<LeaderUpgradeDefinition> upgrades)
    {
        LeaderUpgradeDefinition? preferred = null;

        foreach (LeaderUpgradeDefinition upgrade in upgrades)
        {
            if (preferred is null || upgrade.Priority > preferred.Priority)
            {
                preferred = upgrade;
            }
        }

        return preferred;
    }
}
