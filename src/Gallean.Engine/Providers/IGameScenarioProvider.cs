using System.Diagnostics.CodeAnalysis;

namespace Gallean.Engine;

public interface IGameScenarioProvider
{
    IReadOnlyList<ScenarioEventDefinition> Events { get; }
    IReadOnlyList<ScenarioLocationDefinition> Locations { get; }
    IReadOnlyList<ScenarioPlayerDefinition> Players { get; }
    IReadOnlyList<ScenarioStackTemplateDefinition> StackTemplates { get; }
    IReadOnlyList<ScenarioVariableDefinition> Variables { get; }
    ScenarioDefinition Definition { get; }

    ScenarioEventDefinition GetEvent(ScenarioEventId id);
    ScenarioLocationDefinition GetLocation(ScenarioLocationId id);
    ScenarioPlayerDefinition GetPlayer(WorldPlayerId id);
    ScenarioStackTemplateDefinition GetStackTemplate(ScenarioStackTemplateId id);
    ScenarioVariableDefinition GetVariable(ScenarioVariableId id);
    bool TryGetVariable(string name, [NotNullWhen(true)] out ScenarioVariableDefinition? variable);
    bool TryGetRaceVariable(WorldRace race, string name, [NotNullWhen(true)] out ScenarioVariableDefinition? variable);
}
