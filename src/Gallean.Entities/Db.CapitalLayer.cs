using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("GCapital.json")]
    public record CapitalLayer(
        [property: DataLookupKey, JsonPropertyName("RACE_TYPE")] RaceType RaceType,
        [property: JsonPropertyName("LAYER")] int Layer,
        [property: JsonPropertyName("BUILD_ID")] Id? BuildingId,
        [property: JsonPropertyName("IMAGE")] string Image,
        [property: JsonPropertyName("ANIMATED")] bool IsAnimated
    );
}
