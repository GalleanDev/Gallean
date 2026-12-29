using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [GlobalDataFile("GmodifW.json", Optional = true)]
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public record UnitWorldModifier(
        [property: DataLookupKey, JsonPropertyName("BELONGS_TO")] Id BelongsToId,
        [property: JsonPropertyName("TYPE")] UnitWorldModifierConditionType Type,
        [property: JsonPropertyName("MODIF_ID")] Id ModifierId,
        [property: JsonPropertyName("LORD_CAT")] LordType? LordCategory = null,
        [property: JsonPropertyName("TERRAIN")] TerrainType? Terrain = null,
        [property: JsonPropertyName("GROUND")] GroundType? Ground = null,
        [property: JsonPropertyName("RACE")] RaceType? Race = null,
        [property: JsonPropertyName("POSITION")] int? Position = null,
        [property: JsonPropertyName("NEAR_MODIF")] Id? NearbyModifierId = null,
        [property: JsonPropertyName("RADIUS")] int? Radius = null,
        [property: JsonPropertyName("HOSTILE")] bool? IsHostile = null,
        [property: JsonPropertyName("SLOTS")] IReadOnlyList<LeaderEquipmentSlotType>? Slots = null,
        [property: JsonPropertyName("ITEM_ID")] Id? ItemId = null,
        [property: JsonPropertyName("GOLD")] int? Gold = null,
        [property: JsonPropertyName("EXPERIENCE")] int? Experience = null,
        [property: JsonPropertyName("VARIABLE")] string? VariableName = null,
        [property: JsonPropertyName("IGNORED_BY")] IReadOnlyList<Id>? IgnoredByModifierIds = null
    );
}
