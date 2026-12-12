using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("LAttRC.json", Optional = true)]
    public record AttackReachCell(
        [property: DataLookupKey, JsonPropertyName("REACH_ID")] int ReachId,
        [property: JsonPropertyName("LINE")] int Line,
        [property: JsonPropertyName("FLANK")] int Flank
    );
}
