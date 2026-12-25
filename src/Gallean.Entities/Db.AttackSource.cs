using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("LattS.json")]
    public record AttackSource(
        [property: DataKey, JsonPropertyName("ID")] int Id,
        [property: JsonPropertyName("TEXT")] string Text,
        [property: JsonPropertyName("NAME_TXT")] Id? NameText = null,
        [property: JsonPropertyName("COLOR_LIGHT")] Color? LightColor = null,
        [property: JsonPropertyName("COLOR_DARK")] Color? DarkColor = null
    );
}
