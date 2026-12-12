using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [ScenarioDataFile("Sbuild.json", PerScenario = true)]
    public record ScenarioBuilding(
        [property: ScenarioKey, JsonPropertyName("NO_SCEN")] ScenarioId ScenarioId,
        [property: DataLookupKey, JsonPropertyName("BUILDS_ID")] Id BuildsId,
        [property: JsonPropertyName("BUILD_ID")] Id BuildingId
    );
}
