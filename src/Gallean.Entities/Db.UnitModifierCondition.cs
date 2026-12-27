using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    public record UnitModifierCondition(
        [property: JsonPropertyName("TYPE")] UnitModifierConditionType Type,
        [property: JsonPropertyName("COMPARE")] UnitModifierComparisonType? Comparison = null,
        [property: JsonPropertyName("VALUE")] int? Value = null,
        [property: JsonPropertyName("LEADER_CAT")] LeaderType? LeaderCategory = null,
        [property: JsonPropertyName("UNIT_ID")] Id? UnitId = null,
        [property: JsonPropertyName("MODIF_ID")] Id? ModifierId = null,
        [property: JsonPropertyName("CLASS")] AttackType? AttackClass = null,
        [property: JsonPropertyName("REACH")] int? AttackReach = null,
        [property: JsonPropertyName("SOURCE")] int? AttackSource = null,
        [property: JsonPropertyName("ABILITY")] LeaderAbilityType? Ability = null
    );
}
