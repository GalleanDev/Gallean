using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("Lbuild.json")]
    public record BuildingCategory(
        [property: DataKey, JsonPropertyName("ID")] int Id,
        [property: JsonPropertyName("TEXT")] BuildingType Type
    );
}
