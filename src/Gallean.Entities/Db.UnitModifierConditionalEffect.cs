using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    public record UnitModifierConditionalEffect(
        [property: JsonPropertyName("TYPE")] UnitModifierItemType Type,
        [property: JsonPropertyName("PERCENT")] int? Percent = null,
        [property: JsonPropertyName("NUMBER")] int? Number = null,
        [property: JsonPropertyName("IMMUNITY")] int? Immunity = null,
        [property: JsonPropertyName("IMMUNECAT")] ImmunityType? ImmunityType = null,
        [property: JsonPropertyName("IMMUNITYC")] AttackType? ImmunityClass = null,
        [property: JsonPropertyName("IMMUNECATC")] ImmunityType? ImmunityClassType = null
    );
}
