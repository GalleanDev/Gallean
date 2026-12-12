using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed class WorldBattleUnitUpgradeResolver(
    WorldPlayerBuildings attackerBuildings,
    WorldPlayerBuildings defenderBuildings,
    IEngineContext context) : IBattleUnitUpgradeResolver
{
    public BattleUnitUpgrade? UpgradeUnit(BattleUnit unit)
    {
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
        UnitStats stats = UnitStatsCalculator.GetStats(definition, unit.Level, unit.Hitpoints, unit.Modifiers, context.Definitions, context.Globals);
        UnitExperience experience = UnitExperienceCalculator.GetExperience(definition, unit.Level, unit.Experience, stats, context.Scenario.Definition);

        if (experience.IsMaxLevel)
        {
            return null;
        }

        WorldPlayerBuildings buildings = unit.Side == BattleSide.Attacker ? attackerBuildings : defenderBuildings;
        UnitUpgrade upgrade = UnitUpgradeCalculator.GetUpgrade(unit.DefinitionId, unit.IsTypeLocked, buildings, context.Definitions);

        return upgrade switch
        {
            UnitUpgrade.TypeUpgrade typeUpgrade => CreateTypeUpgrade(typeUpgrade.ToUnitId, unit.Modifiers),
            UnitUpgrade.DynamicUpgrade => CreateDynamicUpgrade(definition, unit.Level + 1, unit.Modifiers),
            UnitUpgrade.Blocked => null
        };
    }

    private BattleUnitUpgrade CreateTypeUpgrade(UnitDefinitionId targetId, ImmutableArray<UnitModifier> modifiers)
    {
        UnitDefinition target = context.Definitions.GetUnit(targetId);
        ImmutableArray<UnitModifier> targetModifiers = UnitNativeModifierCalculator.GetModifiers(target, modifiers);
        int maxHitpoints = UnitStatsCalculator.GetMaxHitpoints(target, target.Level, targetModifiers, context.Definitions, context.Globals);

        return new BattleUnitUpgrade(target.Id, target.Level, maxHitpoints, maxHitpoints);
    }

    private BattleUnitUpgrade CreateDynamicUpgrade(UnitDefinition definition, int level, ImmutableArray<UnitModifier> modifiers)
    {
        int maxHitpoints = UnitStatsCalculator.GetMaxHitpoints(definition, level, modifiers, context.Definitions, context.Globals);

        return new BattleUnitUpgrade(definition.Id, level, maxHitpoints, maxHitpoints);
    }
}
