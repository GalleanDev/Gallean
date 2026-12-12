using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("Gattacks.json")]
    public record Attack(
        [property: DataKey, JsonPropertyName("ATT_ID")] Id AttackId,
        [property: JsonPropertyName("NAME_TXT")] string NameText,
        [property: JsonPropertyName("DESC_TXT")] string DescriptionText,
        [property: JsonPropertyName("INITIATIVE")] int Initiative,
        [property: JsonPropertyName("SOURCE")] int Source,
        [property: JsonPropertyName("CLASS")] AttackType Type,
        [property: JsonPropertyName("POWER")] int Power,
        [property: JsonPropertyName("REACH")] int Reach,
        [property: JsonPropertyName("QTY_HEAL")] int? QuantityHeal,
        [property: JsonPropertyName("QTY_DAM")] int? QuantityDamage,
        [property: JsonPropertyName("LEVEL")] int? Level,
        [property: JsonPropertyName("ALT_ATTACK")] Id? AltAttackId,
        [property: JsonPropertyName("INFINITE")] bool? Infinite,
        [property: JsonPropertyName("QTY_WARDS")] int? QuantityWards,
        [property: JsonPropertyName("WARD1")] Id? Ward1,
        [property: JsonPropertyName("WARD2")] Id? Ward2,
        [property: JsonPropertyName("WARD3")] Id? Ward3,
        [property: JsonPropertyName("WARD4")] Id? Ward4,
        [property: JsonPropertyName("CRIT_HIT")] bool? CritHit,
        [property: JsonPropertyName("CRIT_DAM")] int? CritDamage = null,
        [property: JsonPropertyName("CRIT_POWER")] int? CritPower = null,
        [property: JsonPropertyName("DAM_RATIO")] int? DamageRatio = null,
        [property: JsonPropertyName("DR_REPEAT")] bool? DamageRatioRepeat = null,
        [property: JsonPropertyName("DAM_SPLIT")] bool? DamageSplit = null,
        [property: JsonPropertyName("WARD5")] Id? Ward5 = null,
        [property: JsonPropertyName("WARD6")] Id? Ward6 = null,
        [property: JsonPropertyName("WARD7")] Id? Ward7 = null,
        [property: JsonPropertyName("WARD8")] Id? Ward8 = null
    );
}
