using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal readonly record struct ScenarioEventConditionContext(
    WorldState State,
    IGameScenarioProvider Scenario,
    IGameDefinitionProvider Definitions,
    IRandomProvider Random,
    GlobalVariables Globals,
    WorldPlayerId TriggererId,
    WorldStack? TriggererStack,
    ImmutableArray<WorldRace> AffectedRaces,
    ScenarioEventTrigger Trigger);
