using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("Gmodif.json")]
    public record UnitModifier(
        [property: DataKey, JsonPropertyName("MODIF_ID")] Id ModifierId,
        [property: JsonPropertyName("SOURCE")] UnitModifierType Type,
        [property: JsonPropertyName("COMMENTS")] string? Comments,
        [property: JsonPropertyName("DESC_TXT")] string? DescriptionText = null,
        [property: JsonPropertyName("NAME_TXT")] string? NameText = null
    );
}
