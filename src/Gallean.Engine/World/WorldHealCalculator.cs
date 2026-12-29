using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Gallean.Engine;

internal static partial class WorldHealCalculator
{
    public sealed record HealInfo(int Hitpoints, WorldResourceSet Cost, WorldCommandError? Error);

    public sealed record ResurrectInfo(int Hitpoints, WorldResourceSet Cost, WorldCommandError? Error);

    public static HealInfo GetHealInfo(WorldState state, WorldUnitGroup group, WorldUnitId unitId, IEngineContext context)
    {
        if (!TryGetTarget(state, group, unitId, context, out WorldUnit? unit, out WorldCommandError? targetError))
        {
            return new HealInfo(0, WorldResourceSet.Empty, targetError);
        }

        if (!unit.IsAlive)
        {
            return new HealInfo(0, WorldResourceSet.Empty, WorldCommandError.UnitDead);
        }

        UnitCosts costs = context.UnitStats.GetUnitCosts(unit.DefinitionId, unit.Level);

        if (costs.HealCost == WorldResourceSet.Empty)
        {
            return new HealInfo(0, WorldResourceSet.Empty, WorldCommandError.UnitHealForbidden);
        }

        UnitStats stats = context.UnitStats.GetWorldUnitStats(unit);

        if (unit.Hitpoints >= stats.MaxHitpoints)
        {
            return new HealInfo(stats.MaxHitpoints, WorldResourceSet.Empty, WorldCommandError.UnitNotWounded);
        }

        WorldResourceSet healCost = GetHealCost(unit, costs, context);
        int missingHitpoints = stats.MaxHitpoints - unit.Hitpoints;
        int affordableHitpoints = GetAffordableHitpoints(state.CurrentPlayer.Resources, healCost);
        int healedHitpoints = Math.Min(missingHitpoints, affordableHitpoints);

        if (healedHitpoints > 0)
        {
            WorldResourceSet cost = ResourceSetCalculator.Multiply(healCost, healedHitpoints);

            return new HealInfo(unit.Hitpoints + healedHitpoints, cost, Error: null);
        }
        else
        {
            WorldResourceSet cost = ResourceSetCalculator.Multiply(healCost, missingHitpoints);

            return new HealInfo(stats.MaxHitpoints, cost, WorldCommandError.InsufficientResources);
        }
    }

    public static ResurrectInfo GetResurrectInfo(WorldState state, WorldUnitGroup group, WorldUnitId unitId, IEngineContext context)
    {
        if (!TryGetTarget(state, group, unitId, context, out WorldUnit? unit, out WorldCommandError? targetError))
        {
            return new ResurrectInfo(0, WorldResourceSet.Empty, targetError);
        }

        if (unit.IsAlive)
        {
            return new ResurrectInfo(0, WorldResourceSet.Empty, WorldCommandError.UnitNotDead);
        }

        UnitCosts costs = context.UnitStats.GetUnitCosts(unit.DefinitionId, unit.Level);
        int hitpoints = context.Globals.ResurrectionHitpoints;

        if (costs.ReviveCost == WorldResourceSet.Empty)
        {
            return new ResurrectInfo(hitpoints, WorldResourceSet.Empty, WorldCommandError.UnitResurrectForbidden);
        }

        WorldResourceSet reviveCost = GetReviveCost(unit, costs, context);

        if (!ResourceSetCalculator.CanAfford(state.CurrentPlayer.Resources, reviveCost))
        {
            return new ResurrectInfo(hitpoints, reviveCost, WorldCommandError.InsufficientResources);
        }

        return new ResurrectInfo(hitpoints, reviveCost, Error: null);
    }

    public static UnitGrid<WorldUnit> RegenerateStack(WorldState state, WorldStack stack, IEngineContext context)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

        if (fortification is not null && FortificationCalculator.GetOwner(fortification) == stack.OwnerId)
        {
            return RegenerateFortificationUnits(state, fortification, stack.Units, context);
        }
        else
        {
            WorldPlayer owner = state.Players[stack.OwnerId];
            WorldRaceDefinition ownerRace = context.Definitions.GetRace(owner.Race);
            WorldMapCell cell = state.Map.GetCellAt(stack.Position);
            int terrainRegeneration = GetTerrainRegeneration(cell, ownerRace, context.Globals);
            int lordRegeneration = GetLordRegeneration(state, owner, context);

            return RegenerateUnits(stack.Units, lordRegeneration + terrainRegeneration, context);
        }
    }

    public static UnitGrid<WorldUnit> RegenerateGarrison(WorldState state, WorldFortification fortification, IEngineContext context)
    {
        return RegenerateFortificationUnits(state, fortification, fortification.Garrison, context);
    }

    private static UnitGrid<WorldUnit> RegenerateFortificationUnits(
        WorldState state,
        WorldFortification fortification,
        UnitGrid<WorldUnit> units,
        IEngineContext context)
    {
        return fortification switch
        {
            WorldCapital capital => RegenerateCapitalUnits(state, capital, units, context),
            WorldCity city => RegenerateCityUnits(state, city, units, context),
            WorldRuin => RegenerateRuinUnits(units, context)
        };
    }

    private static UnitGrid<WorldUnit> RegenerateCapitalUnits(
        WorldState state,
        WorldCapital capital,
        UnitGrid<WorldUnit> units,
        IEngineContext context)
    {
        WorldPlayer owner = state.Players[capital.OwnerId];
        int lordRegeneration = GetLordRegeneration(state, owner, context);
        int capitalRegeneration = FortificationCalculator.GetRegeneration(capital, state, context);

        return RegenerateUnits(units, lordRegeneration + capitalRegeneration, context);
    }

    private static UnitGrid<WorldUnit> RegenerateCityUnits(
        WorldState state,
        WorldCity city,
        UnitGrid<WorldUnit> units,
        IEngineContext context)
    {
        WorldPlayer owner = state.Players[city.OwnerId];
        int lordRegeneration = GetLordRegeneration(state, owner, context);
        int cityRegeneration = FortificationCalculator.GetRegeneration(city, state, context);

        return RegenerateUnits(units, lordRegeneration + cityRegeneration, context);
    }

    private static UnitGrid<WorldUnit> RegenerateRuinUnits(UnitGrid<WorldUnit> units, IEngineContext context)
    {
        UnitGrid<WorldUnit>.Builder builder = new();

        foreach ((WorldUnit unit, GridPosition position) in units.GetUnits())
        {
            UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
            UnitStats stats = context.UnitStats.GetWorldUnitStats(unit);
            WorldUnit updatedUnit = RegenerateUnit(unit, stats, context.Globals.RuinRegeneration);
            builder.Place(updatedUnit, position, definition.IsLarge);
        }

        return builder.Build();
    }

    private static UnitGrid<WorldUnit> RegenerateUnits(UnitGrid<WorldUnit> units, int bonusRegeneration, IEngineContext context)
    {
        UnitGrid<WorldUnit>.Builder builder = new();

        foreach ((WorldUnit unit, GridPosition position) in units.GetUnits())
        {
            UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
            UnitStats stats = context.UnitStats.GetWorldUnitStats(unit);
            WorldUnit updatedUnit = RegenerateUnit(unit, stats, stats.Regeneration + bonusRegeneration);

            builder.Place(updatedUnit, position, definition.IsLarge);
        }

        return builder.Build();
    }

    private static WorldUnit RegenerateUnit(WorldUnit unit, UnitStats stats, int regeneration)
    {
        if (unit.IsAlive)
        {
            int regeneratedHitpoints = stats.MaxHitpoints * regeneration / 100;

            return unit with { Hitpoints = Math.Min(stats.MaxHitpoints, unit.Hitpoints + regeneratedHitpoints) };
        }
        else
        {
            return unit;
        }
    }

    private static int GetLordRegeneration(WorldState state, WorldPlayer player, IEngineContext context)
    {
        WorldPlan plan = WorldPlan.For(state);

        if (plan.IsPlayerDefeated(player.Id) || !WorldHelpers.IsRacePlayable(player.Race))
        {
            return 0;
        }
        else
        {
            LordDefinition lord = context.Definitions.GetLord(player.LordId);

            return lord.Category switch
            {
                LordCategory.Warrior => context.Globals.LordWarriorRegeneration,
                LordCategory.Mage => 0,
                LordCategory.Guildmaster => 0
            };
        }
    }

    private static WorldResourceSet GetHealCost(WorldUnit unit, UnitCosts costs, IEngineContext context)
    {
        int discountPercent = 0;

        foreach (UnitModifierEffects modifierEffects in GetModifierEffects(unit, context))
        {
            discountPercent += modifierEffects.HealDiscountPercent;
        }

        return Discount(costs.HealCost, discountPercent, context.Globals.MinHealCost);
    }

    private static WorldResourceSet GetReviveCost(WorldUnit unit, UnitCosts costs, IEngineContext context)
    {
        int discountPercent = 0;

        foreach (UnitModifierEffects modifierEffects in GetModifierEffects(unit, context))
        {
            discountPercent += modifierEffects.ReviveDiscountPercent;
        }

        return Discount(costs.ReviveCost, discountPercent, context.Globals.MinReviveCost);
    }

    private static ImmutableArray<UnitModifierEffects> GetModifierEffects(WorldUnit unit, IEngineContext context)
    {
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);

        return UnitModifierCalculator.GetEffectsAtAnyHitpoints(unit.Modifiers, definition, unit.Level, context.Definitions);
    }

    private static WorldResourceSet Discount(WorldResourceSet cost, int discountPercent, int minAmount)
    {
        int percent = Math.Clamp(discountPercent, 0, 100);

        return new WorldResourceSet(
            Discount(cost.Gold, percent, minAmount),
            Discount(cost.DeathMana, percent, minAmount),
            Discount(cost.RuneMana, percent, minAmount),
            Discount(cost.LifeMana, percent, minAmount),
            Discount(cost.InfernalMana, percent, minAmount),
            Discount(cost.GroveMana, percent, minAmount));

        static int Discount(int amount, int discountPercent, int minAmount)
        {
            int discounted = (int)Math.Round(amount * (100 - discountPercent) / 100.0, MidpointRounding.AwayFromZero);

            return Math.Max(discounted, Math.Min(amount, minAmount));
        }
    }

    private static int GetAffordableHitpoints(WorldResourceSet available, WorldResourceSet costPerHitpoint)
    {
        int affordable = int.MaxValue;

        affordable = Limit(affordable, available.Gold, costPerHitpoint.Gold);
        affordable = Limit(affordable, available.DeathMana, costPerHitpoint.DeathMana);
        affordable = Limit(affordable, available.RuneMana, costPerHitpoint.RuneMana);
        affordable = Limit(affordable, available.LifeMana, costPerHitpoint.LifeMana);
        affordable = Limit(affordable, available.InfernalMana, costPerHitpoint.InfernalMana);
        affordable = Limit(affordable, available.GroveMana, costPerHitpoint.GroveMana);

        if (affordable != int.MaxValue)
        {
            return affordable;
        }
        else
        {
            return 0;
        }

        static int Limit(int affordable, int available, int costPerHitpoint)
        {
            if (costPerHitpoint > 0)
            {
                return Math.Min(affordable, available / costPerHitpoint);
            }
            else
            {
                return affordable;
            }
        }
    }

    private static int GetTerrainRegeneration(WorldMapCell cell, WorldRaceDefinition race, GlobalVariables globals)
    {
        if (cell.Terrain == race.NativeTerrain)
        {
            return globals.NativeTerrainRegeneration;
        }
        else
        {
            return 0;
        }
    }

    private static bool TryGetTarget(
        WorldState state,
        WorldUnitGroup group,
        WorldUnitId unitId,
        IEngineContext context,
        [NotNullWhen(true)] out WorldUnit? unit,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        unit = null;

        if (!WorldUnitGroupCalculator.TryGetCity(state, group, out _, out error))
        {
            return false;
        }

        if (!PlayerBuildingsCalculator.IsAcquired(state.CurrentPlayer.Buildings, WorldPlayerBuildingCategory.Heal, context.Definitions))
        {
            error = WorldCommandError.HealBuildingRequired;
            return false;
        }

        UnitGrid<WorldUnit> units = WorldUnitGroupCalculator.GetUnits(state, group);

        if (!units.TryGetUnit(unitId, out (WorldUnit Unit, GridPosition Position) entry))
        {
            error = WorldCommandError.UnitNotFound;
            return false;
        }

        unit = entry.Unit;

        return true;
    }
}
