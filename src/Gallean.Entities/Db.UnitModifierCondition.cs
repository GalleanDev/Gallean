using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    public record UnitModifierCondition(
        [property: JsonPropertyName("TYPE")] UnitModifierConditionType Type,
        [property: JsonPropertyName("COMPARE")] UnitModifierComparisonType Comparison,
        [property: JsonPropertyName("VALUE")] int Value
    );
}
