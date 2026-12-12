using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class TurnStartedGrantAiAutoExperienceRule(IEngineContext context) : WorldEventRule(context)
    {
        private sealed record UnitLevels(int Leader, int Soldier);

        public override EventRuleResult<WorldEvent> Visit(WorldTurnStartedEvent ev, WorldState state)
        {
            WorldPlayer player = state.Players[ev.PlayerId];

            if (!player.IsAi)
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            if (player.Race == WorldRace.Neutral &&
                Context.Scenario.Definition.SuggestedLevel > Context.Globals.AiAutoExperienceNeutralMaxSuggestedLevel)
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            WorldAiAttitudeDefinition attitude = Context.Definitions.GetAiAttitude(player.AiAttitude);
            int stackPercent = GetAutoExperiencePercent(attitude, state.Difficulty);
            int garrisonPercent = stackPercent * Context.Globals.AiAutoExperienceGarrisonMultiplier;
            UnitLevels targetLevels = GetTargetLevels(player, state);
            List<WorldEvent> events = [];

            foreach (WorldStack stack in state.Stacks.Values)
            {
                if (stack.OwnerId == ev.PlayerId && IsUnexplored(stack.Position, state))
                {
                    UnitGrid<WorldUnit> trainedUnits = TrainUnits(stack.Units, stackPercent, targetLevels, player.Buildings);

                    events.AddRange(CreateTrainingEvents(new WorldUnitGroup.Stack(stack.Id), stack.Units, trainedUnits));
                    events.AddRange(LeaderUpgradeCalculator.CreateUpgradeEvents(stack, trainedUnits, Context.Definitions, Context.Globals));
                }
            }

            foreach (WorldFortification fortification in state.Fortifications.Values)
            {
                if (fortification.Owner == ev.PlayerId && IsUnexplored(fortification.Entrance, state))
                {
                    UnitGrid<WorldUnit> trainedUnits = TrainUnits(fortification.Garrison, garrisonPercent, targetLevels, player.Buildings);

                    events.AddRange(CreateTrainingEvents(new WorldUnitGroup.Fortification(fortification.Id), fortification.Garrison, trainedUnits));
                }
            }

            return EventRuleResult<WorldEvent>.Append([.. events]);
        }

        private static int GetAutoExperiencePercent(WorldAiAttitudeDefinition attitude, WorldDifficulty difficulty)
        {
            return difficulty switch
            {
                WorldDifficulty.Easy => attitude.EasyAutoExperiencePercent,
                WorldDifficulty.Average => attitude.AverageAutoExperiencePercent,
                WorldDifficulty.Hard => attitude.HardAutoExperiencePercent,
                WorldDifficulty.VeryHard => attitude.VeryHardAutoExperiencePercent
            };
        }

        private static bool IsUnexplored(WorldPosition position, WorldState state)
        {
            ImmutableArray<WorldPosition> tiles = [position, .. position.GetAdjacentPositions()];

            foreach (WorldPlayer player in state.Players.Values)
            {
                if (!player.IsAi)
                {
                    foreach (WorldPosition tile in tiles)
                    {
                        if (state.Map.IsValidPosition(tile) && player.FogOfWar.Get(tile.X, tile.Y))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static List<WorldEvent> CreateTrainingEvents(
            WorldUnitGroup group,
            UnitGrid<WorldUnit> units,
            UnitGrid<WorldUnit> trainedUnits)
        {
            List<WorldEvent> events = [];

            foreach ((WorldUnit unit, GridPosition _) in units.GetUnits())
            {
                WorldUnit trainedUnit = trainedUnits.GetUnit(unit.Id);

                if (trainedUnit.DefinitionId != unit.DefinitionId || trainedUnit.Level != unit.Level)
                {
                    events.Add(new WorldUnitUpgradedEvent(group, unit.Id, trainedUnit.DefinitionId, trainedUnit.Level, trainedUnit.Hitpoints));
                }
                else if (trainedUnit.Experience != unit.Experience)
                {
                    events.Add(new WorldUnitExperienceGainedEvent(group, unit.Id, trainedUnit.Experience - unit.Experience));
                }
            }

            return events;
        }

        private UnitLevels GetTargetLevels(WorldPlayer player, WorldState state)
        {
            UnitLevels humanLevels = new(0, 0);
            UnitLevels playerLevels = new(0, 0);

            foreach (WorldStack stack in state.Stacks.Values)
            {
                WorldPlayer owner = state.Players[stack.OwnerId];

                if (!owner.IsAi)
                {
                    humanLevels = GetStackLevels(humanLevels, stack);
                }
                else if (owner.Id == player.Id)
                {
                    playerLevels = GetStackLevels(playerLevels, stack);
                }
            }

            int percent = GetTargetLevelPercent(player, state.Difficulty);
            int leaderLevel = GetTargetLevel(humanLevels.Leader, playerLevels.Leader, percent);
            int soldierLevel = GetTargetLevel(humanLevels.Soldier, playerLevels.Soldier, percent);

            return new UnitLevels(leaderLevel, soldierLevel);

            static int GetTargetLevel(int humanLevel, int playerLevel, int percent)
            {
                int targetLevel = humanLevel * percent / 100;

                if (playerLevel < targetLevel)
                {
                    return targetLevel;
                }
                else
                {
                    return 0;
                }
            }
        }

        private UnitLevels GetStackLevels(UnitLevels levels, WorldStack stack)
        {
            int leaderLevel = levels.Leader;
            int soldierLevel = levels.Soldier;

            foreach ((WorldUnit unit, GridPosition _) in stack.Units.GetUnits())
            {
                if (IsLeader(unit))
                {
                    leaderLevel = Math.Max(leaderLevel, unit.Level);
                }
                else
                {
                    soldierLevel = Math.Max(soldierLevel, unit.Level);
                }
            }

            return new UnitLevels(leaderLevel, soldierLevel);
        }

        private int GetTargetLevelPercent(WorldPlayer player, WorldDifficulty difficulty)
        {
            if (player.Race != WorldRace.Neutral)
            {
                return difficulty switch
                {
                    WorldDifficulty.Easy => Context.Globals.AiAutoExperienceTargetLevelPercentEasy,
                    WorldDifficulty.Average => Context.Globals.AiAutoExperienceTargetLevelPercentAverage,
                    WorldDifficulty.Hard => Context.Globals.AiAutoExperienceTargetLevelPercentHard,
                    WorldDifficulty.VeryHard => Context.Globals.AiAutoExperienceTargetLevelPercentVeryHard
                };
            }
            else
            {
                return 0;
            }
        }

        private bool IsLeader(WorldUnit unit)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);

            return definition.Leadership is > 0;
        }

        private UnitGrid<WorldUnit> TrainUnits(
            UnitGrid<WorldUnit> units,
            int percent,
            UnitLevels targetLevels,
            WorldPlayerBuildings buildings)
        {
            UnitGrid<WorldUnit> trainedUnits = units;

            foreach ((WorldUnit unit, GridPosition _) in units.GetUnits())
            {
                trainedUnits = trainedUnits.Replace(unit, TrainUnit(unit, percent, targetLevels, buildings));
            }

            return trainedUnits;
        }

        private WorldUnit TrainUnit(WorldUnit unit, int percent, UnitLevels targetLevels, WorldPlayerBuildings buildings)
        {
            UnitExperience experience = Context.UnitStats.GetWorldUnitExperience(unit);

            if (CanGainExperience(unit, experience))
            {
                int targetLevel = IsLeader(unit) ? targetLevels.Leader : targetLevels.Soldier;
                bool isBelowTargetLevel = unit.Level < targetLevel;
                int unitPercent = isBelowTargetLevel ? percent * Context.Globals.AiAutoExperienceCatchUpMultiplier : percent;
                int trainedExperience = experience.Current + (experience.NextLevel * unitPercent / 100);

                if (trainedExperience < experience.NextLevel)
                {
                    return unit with { Experience = trainedExperience };
                }
                else
                {
                    UnitUpgrade upgrade = UnitUpgradeCalculator.GetUpgrade(unit.DefinitionId, unit.IsTypeLocked, buildings, Context.Definitions);

                    if (CanUpgrade(upgrade) || isBelowTargetLevel)
                    {
                        return UpgradeUnit(unit, upgrade);
                    }
                    else
                    {
                        return unit with { Experience = Math.Max(experience.Current, experience.NextLevel - 1) };
                    }
                }
            }
            else
            {
                return unit;
            }
        }

        private static bool CanGainExperience(WorldUnit unit, UnitExperience experience)
        {
            return unit.IsAlive && !experience.IsMaxLevel;
        }

        private static bool CanUpgrade(UnitUpgrade upgrade)
        {
            return upgrade switch
            {
                UnitUpgrade.TypeUpgrade => true,
                UnitUpgrade.DynamicUpgrade => true,
                UnitUpgrade.Blocked => false
            };
        }

        private WorldUnit UpgradeUnit(WorldUnit unit, UnitUpgrade upgrade)
        {
            return upgrade switch
            {
                UnitUpgrade.TypeUpgrade typeUpgrade => CreateTypeUpgrade(unit, typeUpgrade.ToUnitId),
                UnitUpgrade.DynamicUpgrade => CreateUpgradedUnit(unit, unit.DefinitionId, unit.Level + 1),
                UnitUpgrade.Blocked blocked => CreateTypeUpgrade(unit, blocked.ToUnitId)
            };
        }

        private WorldUnit CreateTypeUpgrade(WorldUnit unit, UnitDefinitionId definitionId)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(definitionId);

            return CreateUpgradedUnit(unit, definition.Id, definition.Level);
        }

        private WorldUnit CreateUpgradedUnit(WorldUnit unit, UnitDefinitionId definitionId, int level)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(definitionId);
            WorldUnit upgradedUnit = unit with
            {
                DefinitionId = definitionId,
                Level = level,
                Experience = 0,
                Modifiers = UnitNativeModifierCalculator.GetModifiers(definition, unit.Modifiers)
            };
            UnitStats stats = Context.UnitStats.GetWorldUnitStats(upgradedUnit);

            return upgradedUnit with { Hitpoints = stats.MaxHitpoints };
        }
    }
}
