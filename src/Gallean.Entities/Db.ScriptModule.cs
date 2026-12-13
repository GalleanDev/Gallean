using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("GScript.json", Optional = true)]
    public record ScriptModule(
        [property: DataKey, JsonPropertyName("NAME")] string Name,
        [property: JsonPropertyName("CODE")] string Code
    );
}
