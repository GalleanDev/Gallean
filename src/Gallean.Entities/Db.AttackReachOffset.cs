using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("LAttRO.json", Optional = true)]
    public record AttackReachOffset(
        [property: DataLookupKey, JsonPropertyName("REACH_ID")] int ReachId,
        [property: JsonPropertyName("LINE")] int Line,
        [property: JsonPropertyName("FLANK")] int Flank
    );
}
