using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("GmodifG.json", Optional = true)]
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public record UnitGroupModifier(
        [property: DataLookupKey, JsonPropertyName("BELONGS_TO")] Id BelongsToId,
        [property: JsonPropertyName("MODIF_ID")] Id ModifierId,
        [property: JsonPropertyName("CONDITIONS")] IReadOnlyList<UnitModifierCondition> Conditions,
        [property: JsonPropertyName("TYPE")] UnitGroupModifierType Type = UnitGroupModifierType.All
    );
}
