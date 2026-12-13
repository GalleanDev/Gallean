using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    public record UnitModifierConditionalEffect(
        [property: JsonPropertyName("TYPE")] UnitModifierItemType Type,
        [property: JsonPropertyName("PERCENT")] decimal? Percent = null,
        [property: JsonPropertyName("NUMBER")] int? Number = null,
        [property: JsonPropertyName("IMMUNITY")] int? Immunity = null,
        [property: JsonPropertyName("IMMUNECAT")] ImmunityType? ImmunityType = null,
        [property: JsonPropertyName("IMMUNITYC")] AttackType? ImmunityClass = null,
        [property: JsonPropertyName("IMMUNECATC")] ImmunityType? ImmunityClassType = null,
        [property: JsonPropertyName("CRIT_DAM")] int? CriticalHitDamage = null,
        [property: JsonPropertyName("CRIT_POWER")] int? CriticalHitPower = null,
        [property: JsonPropertyName("SOURCE")] int? AttackSource = null,
        [property: JsonPropertyName("REACH")] int? AttackReach = null,
        [property: JsonPropertyName("INFINITE")] bool? AttackInfinite = null,
        [property: JsonPropertyName("ATCK_TWICE")] bool? AttackTwice = null,
        [property: JsonPropertyName("CLASS")] AttackType? AttackClass = null,
        [property: JsonPropertyName("ATTACK_ID")] Id? AttackId = null,
        [property: JsonPropertyName("CONVERSION")] AttackConversionType? AttackConversion = null,
        [property: JsonPropertyName("COMPOUND")] bool? Compound = null,
        [property: JsonPropertyName("MODIF_ID")] Id? ModifierId = null
    );
}
