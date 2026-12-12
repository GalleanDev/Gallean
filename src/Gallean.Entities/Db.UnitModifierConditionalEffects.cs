using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("GmodifA.json", Optional = true)]
    public record UnitModifierConditionalEffects(
        [property: DataLookupKey, JsonPropertyName("BELONGS_TO")] Id BelongsToId,
        [property: JsonPropertyName("CONDITIONS")] IReadOnlyList<UnitModifierCondition> Conditions,
        [property: JsonPropertyName("EFFECTS")] IReadOnlyList<UnitModifierConditionalEffect> Effects,
        [property: JsonPropertyName("ATTACK2")] bool IsSecondaryAttack = false,
        [property: JsonPropertyName("WOUND_SCALED")] bool IsWoundScaled = false
    );
}
