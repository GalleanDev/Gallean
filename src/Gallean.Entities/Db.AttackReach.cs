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
        [property: JsonPropertyName("AREA")] AttackAreaType? Area = null,
        [property: JsonPropertyName("BOTH_LINES")] bool? BothLines = null,
        [property: JsonPropertyName("FOLLOWS_ATT")] bool? FollowsAttacker = null,
        [property: JsonPropertyName("PICK_TYPE")] AttackPickType? PickType = null,
        [property: JsonPropertyName("PICK_COUNT")] int? PickCount = null,
        [property: JsonPropertyName("PICK_LEVELS")] int? PickLevels = null,
        [property: JsonPropertyName("PICK_CHAIN")] bool? PickChain = null,
        [property: JsonPropertyName("PICK_WEIGHT")] int? PickWeight = null,
        [property: JsonPropertyName("WOUND_HP")] int? WoundHitpoints = null,
        [property: JsonPropertyName("PIERCE")] int? Pierce = null,
        [property: JsonPropertyName("INNER_AREA")] AttackAreaType? InnerArea = null,
        [property: JsonPropertyName("LEVEL_CHANCE")] int? LevelChance = null,
        [property: JsonPropertyName("LEVEL_CHANCE_MAX")] int? LevelChanceMax = null
    );
}
