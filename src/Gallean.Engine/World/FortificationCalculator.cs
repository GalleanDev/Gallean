using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class FortificationCalculator
{
    public const int CapitalFootprint = 5;
    public const int CityFootprint = 4;
    public const int RuinFootprint = 3;
    public const int SiteFootprint = 3;

    private static readonly ImmutableArray<(int X, int Y)> ExitOffsets = [(1, 1), (0, 1), (1, 0), (-1, 1), (1, -1)];

    public static WorldFootprint CreateFootprint(WorldPosition entrance, int size)
    {
        return new WorldFootprint(new WorldPosition(entrance.X - size + 1, entrance.Y - size + 1), size, size);
    }

    public static WorldPosition GetEntrance(WorldFootprint footprint)
    {
        return new WorldPosition(footprint.TopLeft.X + footprint.Width - 1, footprint.TopLeft.Y + footprint.Height - 1);
    }

    public static WorldPosition GetCenter(WorldFootprint footprint)
    {
        return new WorldPosition(footprint.TopLeft.X + footprint.Width / 2, footprint.TopLeft.Y + footprint.Height / 2);
    }

    public static WorldPlayerId? GetOwner(WorldFortification fortification)
    {
        return fortification switch
        {
            WorldCapital capital => GetCapitalOwner(capital),
            WorldCity city => city.OwnerId,
            WorldRuin => null
        };
    }

    public static WorldPosition? FindExit(
        WorldFortification fortification,
        WorldStack stack,
        WorldState state,
        IGameDefinitionProvider definitions)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);
        WorldPosition entrance = GetEntrance(fortification.Footprint);

        foreach ((int x, int y) in ExitOffsets)
        {
            WorldPosition position = new(entrance.X + x, entrance.Y + y);

            if (plan.CanPlaceStackAt(position, profile))
            {
                WorldStack? interceptingStack =
                    PathTraversalCalculator.FindInterceptingStack(state, plan, stack, profile, position, definitions);

                if (interceptingStack is null)
                {
                    return position;
                }
            }
        }

        return null;
    }

    public static bool CanCapture(WorldStack stack, IGameDefinitionProvider definitions)
    {
        (WorldUnit leader, _, UnitDefinition leaderDefinition) = stack.GetLeader(definitions);

        if (!leader.IsAlive)
        {
            return false;
        }
        else if (leaderDefinition.Category is UnitCategory.Summon or UnitCategory.Illusion)
        {
            return false;
        }
        else if (leaderDefinition.LeaderCategory is UnitLeaderCategory.Thief)
        {
            return false;
        }
        else
        {
            return true;
        }
    }

    public static int GetArmorBonus(WorldFortification fortification, WorldState state, IGameDefinitionProvider definitions)
    {
        UnitModifierDefinitionId? modifierId = GetProtectionModifierId(fortification, state, definitions);

        if (modifierId is not null)
        {
            UnitModifierDefinition modifier = definitions.GetUnitModifier(modifierId.Value);

            return modifier.Effects.Armor.Flat;
        }
        else
        {
            return 0;
        }
    }

    public static bool IsRioting(WorldFortification fortification)
    {
        return fortification switch
        {
            WorldCapital => false,
            WorldCity city => city.RiotTurns > 0,
            WorldRuin => false
        };
    }

    public static bool IsDefended(WorldFortification fortification)
    {
        return fortification switch
        {
            WorldCapital capital => capital.Garrison.HasAliveUnits(),
            WorldCity city => city.Garrison.HasAliveUnits(),
            WorldRuin ruin => ruin.LooterId is null && ruin.Garrison.HasAliveUnits()
        };
    }

    public static bool IsHostile(WorldFortification fortification, WorldStack stack, WorldState state)
    {
        if (IsDefended(fortification))
        {
            return fortification switch
            {
                WorldCapital { CapturedById: null } capital => DiplomacyCalculator.IsHostile(state, stack.OwnerId, capital.OwnerId),
                WorldCapital => true,
                WorldCity city => DiplomacyCalculator.IsHostile(state, stack.OwnerId, city.OwnerId),
                WorldRuin => true
            };
        }
        else
        {
            return false;
        }
    }

    public static bool CanEnter(WorldFortification fortification)
    {
        return fortification switch
        {
            WorldCapital capital => capital.CapturedById is null,
            WorldCity => true,
            WorldRuin => false
        };
    }

    public static int GetThiefProtection(WorldFortification fortification, GlobalVariables globals)
    {
        return fortification switch
        {
            WorldCapital => GetCityThiefProtection(globals.CapitalCityLevel, globals),
            WorldCity city => GetCityThiefProtection(city.DefinitionId.Level, globals),
            WorldRuin => 0
        };
    }

    public static int GetVisionRadius(WorldFortification fortification, IEngineContext context)
    {
        return fortification switch
        {
            WorldCapital => context.Globals.CapitalVisionRadius,
            WorldCity city => GetCityVisionRadius(city, context.Definitions),
            WorldRuin => 0
        };
    }

    public static int GetRegeneration(WorldFortification fortification, WorldState state, IEngineContext context)
    {
        return fortification switch
        {
            WorldCapital capital => GetCapitalRegeneration(capital, state, context.Definitions),
            WorldCity city => GetCityRegeneration(city, context.Definitions),
            WorldRuin => context.Globals.RuinRegeneration
        };
    }

    public static int GetTerrainGrowth(WorldFortification fortification, GlobalVariables globals)
    {
        return fortification switch
        {
            WorldCapital => globals.CapitalTerrainTilesPerTurn,
            WorldCity city => GetCityTerrainGrowth(city.DefinitionId.Level, globals),
            WorldRuin => 0
        };
    }

    public static int GetCaptureTerrainGrowth(WorldFortification fortification, GlobalVariables globals)
    {
        return fortification switch
        {
            WorldCapital => 0,
            WorldCity city => GetCityCaptureTerrainGrowth(city, globals),
            WorldRuin => 0
        };
    }

    public static WorldState UpdateUnitModifiers(WorldState state, IGameDefinitionProvider definitions)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldState result = state;

        foreach (WorldStack stack in state.Stacks.Values)
        {
            WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

            UnitModifierDefinitionId? modifierId;
            if (fortification is not null)
            {
                modifierId = GetProtectionModifierId(fortification, state, definitions);
            }
            else
            {
                modifierId = null;
            }

            if (!HasProtection(stack.Units, modifierId))
            {
                UnitGrid<WorldUnit> units = SetProtection(stack.Units, modifierId);
                result = result with { Stacks = result.Stacks.SetItem(stack.Id, stack with { Units = units }) };
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            UnitModifierDefinitionId? modifierId = GetProtectionModifierId(fortification, state, definitions);

            if (!HasProtection(fortification.Garrison, modifierId))
            {
                UnitGrid<WorldUnit> garrison = SetProtection(fortification.Garrison, modifierId);
                result = result with { Fortifications = result.Fortifications.SetItem(fortification.Id, fortification with { Garrison = garrison }) };
            }
        }

        return result;
    }

    public static UnitGrid<WorldUnit> RemoveUnitModifiers(UnitGrid<WorldUnit> units)
    {
        return SetProtection(units, modifierId: null);
    }

    private static bool HasProtection(UnitGrid<WorldUnit> units, UnitModifierDefinitionId? modifierId)
    {
        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            if (GetProtection(unit) != modifierId)
            {
                return false;
            }
        }

        return true;
    }

    private static UnitModifierDefinitionId? GetProtection(WorldUnit unit)
    {
        foreach (UnitModifier modifier in unit.Modifiers)
        {
            if (modifier.Source is UnitModifierSource.Fortification)
            {
                return modifier.DefinitionId;
            }
        }

        return null;
    }

    private static UnitGrid<WorldUnit> SetProtection(UnitGrid<WorldUnit> units, UnitModifierDefinitionId? modifierId)
    {
        UnitGrid<WorldUnit> result = units;

        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            ImmutableArray<UnitModifier> modifiers = unit.Modifiers.RemoveAll(modifier => modifier.Source is UnitModifierSource.Fortification);

            if (modifierId is not null)
            {
                modifiers = modifiers.Add(UnitModifier.FromFortification(modifierId.Value));
            }

            result = result.Replace(unit, unit with { Modifiers = modifiers });
        }

        return result;
    }

    private static UnitModifierDefinitionId? GetProtectionModifierId(
        WorldFortification fortification,
        WorldState state,
        IGameDefinitionProvider definitions)
    {
        return fortification switch
        {
            WorldCapital capital => GetCapitalProtectionModifierId(capital, state, definitions),
            WorldCity city => GetCityProtectionModifierId(city, definitions),
            WorldRuin => null
        };
    }

    private static UnitModifierDefinitionId? GetCapitalProtectionModifierId(
        WorldCapital capital,
        WorldState state,
        IGameDefinitionProvider definitions)
    {
        WorldPlayer owner = state.Players[capital.OwnerId];
        WorldRaceDefinition race = definitions.GetRace(owner.Race);

        return race.CapitalProtectionModifierId;
    }

    private static UnitModifierDefinitionId? GetCityProtectionModifierId(WorldCity city, IGameDefinitionProvider definitions)
    {
        WorldCityDefinition definition = definitions.GetCity(city.DefinitionId);

        return definition.ProtectionModifierId;
    }

    private static WorldPlayerId? GetCapitalOwner(WorldCapital capital)
    {
        if (capital.CapturedById is null)
        {
            return capital.OwnerId;
        }
        else
        {
            return null;
        }
    }

    private static int GetCapitalRegeneration(WorldCapital capital, WorldState state, IGameDefinitionProvider definitions)
    {
        WorldPlayer owner = state.Players[capital.OwnerId];
        WorldRaceDefinition race = definitions.GetRace(owner.Race);

        return race.CapitalRegeneration;
    }

    private static int GetCityRegeneration(WorldCity city, IGameDefinitionProvider definitions)
    {
        WorldCityDefinition definition = definitions.GetCity(city.DefinitionId);

        return definition.Regeneration;
    }

    private static int GetCityVisionRadius(WorldCity city, IGameDefinitionProvider definitions)
    {
        WorldCityDefinition definition = definitions.GetCity(city.DefinitionId);

        return definition.VisionRadius;
    }

    private static int GetCityCaptureTerrainGrowth(WorldCity city, GlobalVariables globals)
    {
        int growth = GetCityTerrainGrowth(city.DefinitionId.Level, globals);

        return globals.CityCaptureTerrainPercent / 100 * growth;
    }

    private static int GetCityTerrainGrowth(int cityLevel, GlobalVariables globals)
    {
        return cityLevel switch
        {
            1 => globals.CityTerrainTilesPerTurnLevel1,
            2 => globals.CityTerrainTilesPerTurnLevel2,
            3 => globals.CityTerrainTilesPerTurnLevel3,
            4 => globals.CityTerrainTilesPerTurnLevel4,
            5 => globals.CityTerrainTilesPerTurnLevel5,
            _ => 0
        };
    }

    private static int GetCityThiefProtection(int cityLevel, GlobalVariables globals)
    {
        return cityLevel switch
        {
            1 => globals.ThiefProtectionCityLevel1,
            2 => globals.ThiefProtectionCityLevel2,
            3 => globals.ThiefProtectionCityLevel3,
            4 => globals.ThiefProtectionCityLevel4,
            5 => globals.ThiefProtectionCityLevel5,
            6 => globals.ThiefProtectionCityLevel6,
            _ => 0
        };
    }
}
