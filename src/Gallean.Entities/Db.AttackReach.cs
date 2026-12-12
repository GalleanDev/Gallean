using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("LAttR.json")]
    public record AttackReach(
        [property: DataKey, JsonPropertyName("ID")] int Id,
        [property: JsonPropertyName("TEXT")] string Text,
        [property: JsonPropertyName("REACH_TXT")] Id? ReachText = null,
        [property: JsonPropertyName("TARGET_TXT")] Id? TargetText = null,
        [property: JsonPropertyName("MELEE")] bool? Melee = null,
        [property: JsonPropertyName("MAX_TARGTS")] int? MaxTargets = null,
        [property: JsonPropertyName("RANGE")] AttackRangeType? Range = null,
        [property: JsonPropertyName("AREA")] AttackAreaType? Area = null
    );
}
