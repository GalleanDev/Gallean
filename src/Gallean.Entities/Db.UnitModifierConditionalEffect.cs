using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    public record UnitModifierConditionalEffect(
        [property: JsonPropertyName("TYPE")] UnitModifierItemType Type,
        [property: JsonPropertyName("PERCENT")] int? Percent = null,
        [property: JsonPropertyName("NUMBER")] int? Number = null
    );
}
