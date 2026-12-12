using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("GUmodif.json", Optional = true)]
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public record UnitNativeModifier(
        [property: JsonPropertyName("UNIT_ID")] Id? UnitId,
        [property: JsonPropertyName("MODIF_1")] Id? Modifier1Id,
        [property: JsonPropertyName("MODIF_2")] Id? Modifier2Id = null,
        [property: JsonPropertyName("MODIF_3")] Id? Modifier3Id = null,
        [property: JsonPropertyName("MODIF_4")] Id? Modifier4Id = null,
        [property: JsonPropertyName("MODIF_5")] Id? Modifier5Id = null,
        [property: JsonPropertyName("MODIF_6")] Id? Modifier6Id = null
    );
}
